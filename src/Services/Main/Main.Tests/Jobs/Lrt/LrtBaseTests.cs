using System.Text.Json;
using Application.Common.Attributes;
using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Common.Interfaces.Events;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Application.Common.LRT;
using Domain.CommonEntities.Job;
using Domain.CommonEnums;
using Domain.Exceptions;
using FluentAssertions;
using Locan.Core.Interfaces;
using Locan.Core.LocalizableMessages;
using Microsoft.Extensions.Logging;
using Moq;
using Persistence;
using Tests.Stubs;

namespace Tests.Jobs.Lrt;

public class LrtBaseTests
{
	[Fact]
	public async Task ExecuteAsync_ValidJob_StartsWorkAndMarksSucceeded()
	{
		var fixture = CreateFixture();
		var lrt = fixture.CreateLrt();

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		lrt.DoWorkCalls.Should().Be(1);
		fixture.Job.Status.Should().Be(JobStatus.Succeeded);
		fixture.UnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
	}

	[Fact]
	public async Task ExecuteAsync_DoWorkFailsWithAttemptsRemaining_RetriesAndThenSucceeds()
	{
		var fixture = CreateFixture(maxAttempts: 3);
		var lrt = fixture.CreateLrt();
		// ReSharper disable once ParameterOnlyUsedForPreconditionCheck.Local
		lrt.Work = x =>
		{
			if (x.DoWorkCalls == 1)
				throw new InvalidOperationException("temporary failure");

			return Task.CompletedTask;
		};

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		lrt.DoWorkCalls.Should().Be(2);
		fixture.Job.Status.Should().Be(JobStatus.Succeeded);
		fixture.Job.Attempts.Should().Be(2);
	}

	[Fact]
	public async Task ExecuteAsync_DoWorkFailsWithoutAttemptsRemaining_MarksFailed()
	{
		var fixture = CreateFixture(maxAttempts: 1);
		var lrt = fixture.CreateLrt();
		lrt.Work = _ => throw new InvalidOperationException("permanent failure");

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		lrt.DoWorkCalls.Should().Be(1);
		fixture.Job.Status.Should().Be(JobStatus.Failed);
		fixture.Job.ErrorMessage.Should().Be("permanent failure");
	}

	[Fact]
	public async Task ExecuteAsync_Interrupted_MarksFailedWithoutRetry()
	{
		var fixture = CreateFixture(maxAttempts: 3);
		var lrt = fixture.CreateLrt();
		lrt.Work = x =>
		{
			x.InterruptForTest("manual stop");
			return Task.CompletedTask;
		};

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		fixture.Job.Status.Should().Be(JobStatus.Failed);
		fixture.Job.Attempts.Should().Be(1);
		fixture.Job.ErrorMessage.Should().Be("manual stop");
	}

	[Fact]
	public async Task ExecuteAsync_WhenCancellationTokenIsCancelled_StopsWithoutFailingJob()
	{
		var fixture = CreateFixture();
		var lrt = fixture.CreateLrt();
		var cancellationTokenSource = new CancellationTokenSource();
		await cancellationTokenSource.CancelAsync();
		lrt.Work = _ => throw new OperationCanceledException(cancellationTokenSource.Token);

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			cancellationTokenSource.Token);

		fixture.Job.Status.Should().Be(JobStatus.Processing);
	}

	[Fact]
	public async Task ExecuteAsync_WhenJobCancellationRequested_CancelsJob()
	{
		var fixture = CreateFixture();
		var lrt = fixture.CreateLrt();
		lrt.Work = x =>
		{
			x.RequestCancellationForTest("cancel requested");
			throw new JobCancellationRequestedException(fixture.JobId);
		};

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		fixture.Job.Status.Should().Be(JobStatus.Cancelled);
		fixture.Job.ErrorMessage.Should().Be("cancel requested");
	}

	[Fact]
	public async Task ExecuteAsync_WhenLeaseLost_StopsWithoutFailingJob()
	{
		var fixture = CreateFixture();
		var lrt = fixture.CreateLrt();
		lrt.Work = _ => throw new JobLeaseLostException(fixture.JobId);

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		fixture.Job.Status.Should().Be(JobStatus.Processing);
	}

	[Fact]
	public async Task ExecuteAsync_DoWorkFailsAfterLeaseLost_LogsOriginalErrorAndStops()
	{
		var fixture = CreateFixture();
		var lrt = fixture.CreateLrt();
		var failure = new InvalidOperationException("storage timeout");
		lrt.Work = _ =>
		{
			fixture.LoseLease();
			throw failure;
		};

		var act = () => lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		await act.Should().NotThrowAsync();
		lrt.DoWorkCalls.Should().Be(1);
		fixture.Job.Status.Should().Be(JobStatus.Processing);
		fixture.Job.Attempts.Should().Be(1);
		fixture.VerifyErrorLogged(failure);
	}

	[Fact]
	public async Task ExecuteAsync_InterruptedAfterLeaseLost_LogsInterruptionAndStops()
	{
		var fixture = CreateFixture();
		var lrt = fixture.CreateLrt();
		lrt.Work = x =>
		{
			fixture.LoseLease();
			x.InterruptForTest("manual stop");
			return Task.CompletedTask;
		};

		var act = () => lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		await act.Should().NotThrowAsync();
		fixture.Job.Status.Should().Be(JobStatus.Processing);
		fixture.Job.ErrorMessage.Should().BeNull();
		fixture.VerifyErrorLogged<LrtInterruptedException>();
	}

	[Fact]
	public async Task ExecuteAsync_DoWorkUpdatesState_PersistsStateAndRenewsLease()
	{
		var fixture = CreateFixture();
		var lrt = fixture.CreateLrt();
		DateTime? renewedLeaseExpiresAt = null;
		lrt.Work = async x =>
		{
			await x.UpdateStateForTest(
				new TestState
				{
					Value = 42
				});
			await x.CaptureStateForTest();
			renewedLeaseExpiresAt = x.CurrentLeaseExpiresAt;
		};

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		using var saved = JsonDocument.Parse(fixture.Job.State);
		saved.RootElement.GetProperty("$lrtVersion").GetInt32().Should().Be(1);
		saved.RootElement.GetProperty("state").GetProperty("Value").GetInt32().Should().Be(42);
		lrt.CapturedState!.Value.Should().Be(42);
		renewedLeaseExpiresAt.Should().NotBeNull();
		fixture.Job.Status.Should().Be(JobStatus.Succeeded);
		fixture.UnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(3));
	}

	[Fact]
	public async Task ExecuteAsync_RetryAfterCheckpoint_PreservesInputAndIndependentState()
	{
		var fixture = CreateFixture("""{"Source":"original"}""");
		var lrt = fixture.CreateLrt();
		lrt.Work = async x =>
		{
			if (x.DoWorkCalls == 1)
			{
				await x.UpdateStateForTest(new TestState { Value = 42 });
				throw new InvalidOperationException("retry");
			}

			await x.CaptureStateForTest();
		};

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		lrt.DoWorkCalls.Should().Be(2);
		lrt.CapturedInput!.Source.Should().Be("original");
		lrt.CapturedState!.Value.Should().Be(42);
		fixture.Job.Status.Should().Be(JobStatus.Succeeded);
	}

	[Fact]
	public async Task ExecuteAsync_DoWorkReadsState_DeserializesCurrentJobState()
	{
		var fixture = CreateFixture("""{"Value":7}""");
		var lrt = fixture.CreateLrt();
		lrt.Work = x => x.CaptureStateForTest();

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		lrt.CapturedState.Should().NotBeNull();
		lrt.CapturedState!.Value.Should().Be(7);
	}

	[Fact]
	public async Task ExecuteAsync_EnvelopeWithoutState_InitializesStateFromInput()
	{
		var fixture = CreateFixture(
			"""{"$lrtVersion":1,"input":{"Source":"original"},"state":null}""");
		var lrt = fixture.CreateLrt();
		lrt.Work = x => x.CaptureStateForTest();

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		lrt.CapturedInput!.Source.Should().Be("original");
		lrt.CapturedState!.Value.Should().Be(0);
	}

	[Fact]
	public async Task ExecuteAsync_RenewLeaseFromDoWork_ExtendsLease()
	{
		var fixture = CreateFixture();
		var lrt = fixture.CreateLrt();
		var previousLeaseExpiresAt = fixture.Job.LeaseExpiresAt!.Value;
		lrt.Work = async x =>
		{
			await x.RenewLeaseForTest(TimeSpan.FromMinutes(10));
			x.CapturedLeaseExpiresAt = x.CurrentLeaseExpiresAt;
		};

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			TestContext.Current.CancellationToken);

		lrt.CapturedLeaseExpiresAt.Should().BeAfter(previousLeaseExpiresAt);
	}

	[Fact]
	public async Task ExecuteAsync_MissingJob_Throws()
	{
		var fixture = CreateFixture();
		fixture
			.JobRepository
			.Setup(x => x.GetById(fixture.JobId, It.IsAny<CancellationToken>()))
			.Returns(() => new ValueTask<Job?>((Job?)null));
		var lrt = fixture.CreateLrt();

		var act = () => lrt.ExecuteAsync(fixture.JobId, fixture.LeaseHolderId);

		await act.Should().ThrowAsync<InvalidOperationException>();
	}

	[Fact]
	public async Task ExecuteAsync_InitializesExecutionContext()
	{
		var fixture = CreateFixture();
		var lrt = fixture.CreateLrt();
		using var cancellationTokenSource = new CancellationTokenSource();
		lrt.Work = x =>
		{
			x.CapturedJobId = x.CurrentJobId;
			x.CapturedLeaseHolderId = x.CurrentLeaseHolderId;
			x.CapturedCancellationToken = x.CurrentCancellationToken;
			x.CapturedInitialized = x.CurrentInitialized;
			return Task.CompletedTask;
		};

		await lrt.ExecuteAsync(
			fixture.JobId,
			fixture.LeaseHolderId,
			cancellationTokenSource.Token);

		lrt.CapturedJobId.Should().Be(fixture.JobId);
		lrt.CapturedLeaseHolderId.Should().Be(fixture.LeaseHolderId);
		lrt.CapturedCancellationToken.Should().Be(cancellationTokenSource.Token);
		lrt.CapturedInitialized.Should().BeTrue();
	}

	private static TestFixture CreateFixture(string initialState = "{}", int maxAttempts = 3)
		=> new(initialState, maxAttempts);

	private sealed class TestFixture
	{
		public TestFixture(string initialState, int maxAttempts)
		{
			LeaseHolderId = Guid.NewGuid();
			Job = SingleRunJob.Create(
				"test-lrt",
				initialState,
				maxAttempts);
			JobId = Job.Id;
			Job.AcquireLease(LeaseHolderId, TimeSpan.FromMinutes(5));

			JobRepository
				.Setup(x => x.GetById(JobId, It.IsAny<CancellationToken>()))
				.Returns(() => new ValueTask<Job?>(Job));

			UnitOfWork.SetupGet(x => x.Context).Returns(new UnitOfWorkContext());

			UnitOfWork
				.Setup(x => x.ExecuteWithTransaction(
					It.IsAny<TransactionalAttribute>(),
					It.IsAny<Func<Task>>(),
					It.IsAny<CancellationToken>()))
				.Returns<TransactionalAttribute, Func<Task>, CancellationToken>((
					_, action,
					_) => action());

			UnitOfWork
				.Setup(x => x.ExecuteWithTransaction(
					It.IsAny<TransactionalAttribute>(),
					It.IsAny<Func<Task<bool>>>(),
					It.IsAny<CancellationToken>()))
				.Returns<TransactionalAttribute, Func<Task<bool>>, CancellationToken>((
					_, action,
					_) => action());

			UnitOfWork
				.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
				.Returns(Task.CompletedTask);

			UnitOfWork
				.Setup(x => x.ReloadAsync(It.IsAny<Job>(), It.IsAny<CancellationToken>()))
				.Returns(Task.CompletedTask);
		}

		public Guid JobId { get; }

		public Guid LeaseHolderId { get; }

		public Job Job { get; }

		public Mock<IRepository<Job, Guid>> JobRepository { get; } = new();

		public Mock<IUnitOfWork> UnitOfWork { get; } = new();

		public MessageBrokerStub Publisher { get; } = new();

		public Mock<ILogger> Logger { get; } = new();

		public void LoseLease()
			=> typeof(Job).GetProperty(nameof(Job.LeaseHolderId))!.SetValue(Job, Guid.NewGuid());

		public void VerifyErrorLogged(Exception exception)
			=> Logger.Verify(
				x => x.Log(
					LogLevel.Error,
					It.IsAny<EventId>(),
					It.IsAny<It.IsAnyType>(),
					exception,
					It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
				Times.Once);

		public void VerifyErrorLogged<TException>() where TException : Exception
			=> Logger.Verify(
				x => x.Log(
					LogLevel.Error,
					It.IsAny<EventId>(),
					It.IsAny<It.IsAnyType>(),
					It.IsAny<TException>(),
					It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
				Times.Once);

		public TestLrt CreateLrt()
			=> new(
				new ApplicationTransactionFactoryStub(
					UnitOfWork.Object,
					Mock.Of<IRepositoryProvider>(provider
						=> provider.Get<Job, Guid>() == JobRepository.Object),
					Mock.Of<IIntegrationEventScope>()),
				Logger.Object);
	}

	private sealed class TestLrt(IApplicationTransactionFactory transactionService, ILogger logger)
		: LrtBase<TestInput, TestState>(
			transactionService,
			logger)
	{
		public Func<TestLrt, Task> Work { get; set; } = _ => Task.CompletedTask;

		public int DoWorkCalls { get; private set; }

		public TestState? CapturedState { get; private set; }

		public TestInput? CapturedInput { get; private set; }

		public DateTime? CapturedLeaseExpiresAt { get; set; }

		public Guid CapturedJobId { get; set; }

		public Guid CapturedLeaseHolderId { get; set; }

		public CancellationToken CapturedCancellationToken { get; set; }

		public bool CapturedInitialized { get; set; }

		public Guid CurrentJobId => JobId;

		public Guid CurrentLeaseHolderId => LeaseHolderId;

		public CancellationToken CurrentCancellationToken => CancellationToken;

		public bool CurrentInitialized => Initialized;

		public DateTime? CurrentLeaseExpiresAt => Job.LeaseExpiresAt;

		public override string SystemName => nameof(TestLrt);

		public override ILocalizableMessage NameLocalizationMessage
			=> new LocalizableMessage("test-lrt-name");

		public override ILocalizableMessage DescriptionLocalizationMessage
			=> new LocalizableMessage("test-lrt-description");

		protected override Task DoWork(TestInput inputState)
		{
			DoWorkCalls++;
			CapturedInput = inputState;
			return Work(this);
		}

		public void InterruptForTest(string reason) => Interrupt(reason);

		public void RequestCancellationForTest(string reason) => Job.RequestCancellation(reason);

		public Task CaptureStateForTest()
		{
			CapturedState = State;
			return Task.CompletedTask;
		}

		public Task UpdateStateForTest(TestState state) => SaveStateAsync(state);

		public Task RenewLeaseForTest(TimeSpan leaseDuration) => RenewLeaseAsync(leaseDuration);
	}

	private class TestInput : IInputState
	{
		public string? Source { get; set; }

		public void ValidateState()
		{
		}
	}

	private sealed class TestState
	{
		public int Value { get; set; }
	}
}
