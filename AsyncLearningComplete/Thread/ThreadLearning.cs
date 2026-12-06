using AsyncLearningComplete.Shared;

namespace AsyncLearningComplete
{
    /// <summary>
    /// Learn what a thread is, and what goes wrong when we use threads.
    ///
    /// SYNC vs ASYNC (in simple words):
    ///   Synchronous  = start something and WAIT until it is finished, then do the next thing.
    ///   Asynchronous = start something and do NOT wait. Carry on with other work.
    ///   (Async does not mean "at the same time". It means "not waiting".)
    ///   Threads are asynchronous by nature: Start() does not wait for the new thread.
    ///
    /// THE TWO PROBLEMS WITH THREADS:
    ///   Issue 1: Making a thread costs a lot (memory and time). Fix: the ThreadPool.
    ///   Issue 2: It is hard to continue AFTER a thread has finished. The ThreadPool does not fix this.
    ///
    /// In the console output, the number in [ ] is the thread id. [1] is the main thread.
    /// More detail: README.md
    /// </summary>
    public class ThreadLearning
    {
        #region Setup: shared event + entry method

        /// <summary>
        /// A "bell" that the worker thread rings when it is finished (used in Example 5).
        /// It is static, so everyone who signs up stays signed up forever.
        /// </summary>
        private static event Action EventFinished = () => { };

        /// <summary>
        /// Runs all the examples one by one: Issue 1 first, then the Issue 2 examples.
        /// </summary>
        public void CallThreadLearningMethods()
        {
            ThreadPoolLearning();
            CommonCode.FunctionEndConsole();

            SimpleThread();
            CommonCode.FunctionEndConsole();

            BlockingThread();
            CommonCode.FunctionEndConsole();

            PollingThread();
            CommonCode.FunctionEndConsole();

            EventBasedWaitCallBack();
            CommonCode.FunctionEndConsole();

            EventBasedWaitCallBackByMethod();
            CommonCode.FunctionEndConsole();
        }

        #endregion

        #region Example 1: ThreadPoolLearning - fixes Issue 1 (threads are expensive)

        /// <summary>
        /// Example 1 - Issue 1.
        /// Problem: making a new thread for every small job costs a lot.
        /// Fix: the ThreadPool keeps a few threads ready and REUSES them.
        /// Solved? Yes for Issue 1. Still not solved: Issue 2 (knowing when a job is done).
        /// </summary>
        private void ThreadPoolLearning()
        {
            const int jobCount = 5;

            CommonCode.Logger("Before ThreadPool example");

            // ---------- PART A: a NEW thread for every job (expensive) ----------
            var newThreadIds = new List<int>();
            var watchNewThread = System.Diagnostics.Stopwatch.StartNew();

            for (var i = 1; i <= jobCount; i++)
            {
                var jobNumber = i; // each job keeps its own number

                var newThread = new Thread(() =>
                {
                    CommonCode.Logger($"New Thread job {jobNumber}");
                    newThreadIds.Add(Thread.CurrentThread.ManagedThreadId);
                });
                newThread.Start(); // creates a brand new thread, just for one small job
                newThread.Join();  // wait, so the jobs run one at a time (fair comparison)
            }

            watchNewThread.Stop();
            CommonCode.Logger($"new Thread: {jobCount} jobs, {newThreadIds.Distinct().Count()} different threads created, {watchNewThread.ElapsedMilliseconds} ms");

            // ---------- PART B: the SAME jobs on the ThreadPool (threads reused) ----------
            var poolThreadIds = new List<int>();
            var watchPool = System.Diagnostics.Stopwatch.StartNew();

            for (var i = 1; i <= jobCount; i++)
            {
                var jobNumber = i;
                var finished = new ManualResetEventSlim(false); // a "job is done" signal

                // Put the job in the pool's queue. A free pool thread will run it.
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    CommonCode.Logger($"ThreadPool job {jobNumber}");
                    poolThreadIds.Add(Thread.CurrentThread.ManagedThreadId);
                    finished.Set(); // tell main: "I'm done"
                });

                finished.Wait(); // main waits here. The pool does NOT fix Issue 2.
            }

            watchPool.Stop();
            CommonCode.Logger($"ThreadPool: {jobCount} jobs, {poolThreadIds.Distinct().Count()} different threads used, {watchPool.ElapsedMilliseconds} ms");
        }

        #endregion

        #region Example 2: SimpleThread - async, but we can't tell when it finishes

        /// <summary>
        /// Example 2 - ASYNC: Start() does not wait. Main carries on straight away.
        /// Problem (Issue 2): we can't tell when the thread is finished, or run something after it.
        /// Solved? No. This is where the problem starts.
        /// </summary>
        private void SimpleThread()
        {
            CommonCode.Logger("Before First Thread");

            new Thread(() =>
            {
                Thread.Sleep(500); // pretend this is slow work
                CommonCode.Logger("Inside First thread"); // runs on the NEW thread
            }).Start(); // does NOT wait

            CommonCode.Logger("After First Thread"); // prints BEFORE "Inside First thread"

            Thread.Sleep(1000); // just a guess, so this example's output doesn't mix with the next
        }

        #endregion

        #region Example 3: BlockingThread - sync: Join() makes main wait

        /// <summary>
        /// Example 3 - SYNC: Join() makes main WAIT until the thread is finished.
        /// Good: the next line runs after the work is done, in the right order, on main.
        /// Bad: main does nothing while it waits (a frozen app, a wasted thread).
        /// Solved? Partly.
        /// </summary>
        private void BlockingThread()
        {
            CommonCode.Logger("Before Blocking Thread");

            var blockingThread = new Thread(() =>
            {
                Thread.Sleep(500); // slow work
                CommonCode.Logger("Inside Blocking thread");
            });
            blockingThread.Start();

            // Main stops here and waits. It can't do anything else.
            blockingThread.Join();

            CommonCode.Logger("After Blocking Thread"); // runs only after the thread is done
        }

        #endregion

        #region Example 4: PollingThread - main keeps asking "done yet?"

        /// <summary>
        /// Example 4 - Main keeps asking "are you done yet?" in a loop.
        /// Bad: main is still stuck (busy asking), it wastes CPU, and the shared flag is not thread-safe.
        /// Solved? No.
        /// </summary>
        private void PollingThread()
        {
            CommonCode.Logger("Before Polling Thread");

            // A flag shared by main and the worker. Not thread-safe as written.
            var pollComplete = false;

            var pollingThread = new Thread(() =>
            {
                CommonCode.Logger("Inside Polling thread");
                Thread.Sleep(500);      // slow work
                pollComplete = true;    // "I'm done"
            });
            pollingThread.Start();

            while (!pollComplete)
            {
                CommonCode.Logger("Polling..."); // "done yet?"
                Thread.Sleep(50); // small pause so the loop doesn't use all the CPU
            }

            CommonCode.Logger("After Polling Thread");
        }

        #endregion

        #region Example 5: EventBasedWaitCallBack - async, but we lose the calling thread

        /// <summary>
        /// Example 5 - ASYNC: main does not wait. The worker runs a callback when it is finished.
        /// Problem: we LOSE the calling thread. The code after the work runs on the WORKER thread,
        /// not on the thread that started it and causes nesting
        /// Solved? Partly.
        /// </summary>
        private void EventBasedWaitCallBack()
        {
            CommonCode.Logger("Before Eventbased Thread");

            var eventThread = new Thread(() =>
            {
                CommonCode.Logger("Inside Eventbased thread");
                Thread.Sleep(500);   // slow work
                EventFinished();     // ring the bell: the callback runs on THIS worker thread
            });

            // Sign up for the bell BEFORE starting the thread
            EventFinished += () =>
            {
                // Look at the thread id in the output: it is the WORKER's, not main's.
                // The thread that started the work does not run this code.
                CommonCode.Logger("Eventbased Thread callback complete");
            };
            eventThread.Start();

            CommonCode.Logger("After Eventbased Thread"); // main is free

            Thread.Sleep(1000); // just a guess, so outputs don't mix
        }

        #endregion

        #region Example 6: EventBasedWaitCallBackByMethod - async, callback passed in

        /// <summary>
        /// Example 6 - ASYNC, same idea as Example 5, but the callback is passed in as a parameter.
        /// Better: no shared static event.
        /// Same problem: the callback still runs on the worker thread and causes nesting
        /// </summary>
        private void EventBasedWaitCallBackByMethod()
        {
            CommonCode.Logger("Before Eventbased by method Thread");

            // This code is NOT run now. It is handed over and the worker runs it later.
            EventThreadCallbackMethod(() =>
            {
                CommonCode.Logger("Eventbased by method Thread callback on complete");
            });

            CommonCode.Logger("After Eventbased by method Thread"); // runs straight away

            Thread.Sleep(1000); // just a guess, so outputs don't mix
        }

        /// <summary>
        /// Helper for Example 6: does the slow work on a new thread, then runs the callback on that same thread.
        /// </summary>
        private void EventThreadCallbackMethod(Action completed)
        {
            new Thread(() =>
            {
                CommonCode.Logger("Inside Event thread method");
                Thread.Sleep(500);   // slow work
                completed();         // runs on this worker thread
            }).Start();              // does NOT wait
        }


        //However that makes every time we want to do something asynchronous a lot of code and not easy to follow.
        #endregion
    }
}