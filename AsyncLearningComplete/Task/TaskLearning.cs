using AsyncLearningComplete.Shared;
using System.Net;

namespace AsyncLearningComplete
{
    /// <summary>
    /// Tutorial part 2: Tasks, async and await.
    ///
    /// WHERE THE THREAD LESSON ENDED:
    ///   Issue 1: making threads is expensive.
    ///   Issue 2: it is hard to continue AFTER a thread has finished
    ///            (block with Join, poll in a loop, or scatter the code into callbacks).
    ///
    /// HOW TASKS HELP:
    ///   Issue 1 -> Task.Run uses the ThreadPool, so threads are reused.
    ///   Issue 2 -> await lets you write "do the work, then continue on the NEXT line"
    ///              without blocking a thread and without splitting your code into callbacks.
    ///   Bonus   -> a Task can carry a return value and an exception.
    ///
    /// REMEMBER: a Task is NOT a thread. It is a promise that some work will finish later.
    ///
    /// In the console output, the number in [ ] is the thread id. [1] is the main thread.
    /// More detail: README.md
    /// </summary>
    public class TaskLearning
    {
        #region Entry method

        /// <summary>
        /// Runs all the examples one by one.
        /// Note: the last one (async void exception) is expected to CRASH the app. That is the lesson.
        /// </summary>
        public void CallTaskLearningMethods()
        {
            CallAsyncVoidMethod();
            CommonCode.FunctionEndConsole();

            CallAsyncTaskMethod();
            CommonCode.FunctionEndConsole();

            UseTaskRunAndAwait();
            CommonCode.FunctionEndConsole();

            WhatRunsBeforeFirstAwait();
            CommonCode.FunctionEndConsole();

            // About the async keyword: it is NOT part of the method's signature.
            // It only tells the compiler to rewrite the method so it can pause at await and resume later.
            // That is why an interface can't declare "async": it is an implementation detail.
            GetResultFromTask();
            CommonCode.FunctionEndConsole();

            // About consuming async methods: the best way to call a method that returns a Task is to
            // be async yourself and await it. So async spreads up the call chain ("contagious").
            CallAsyncMethodTwoWays();
            CommonCode.FunctionEndConsole();

            CompareContinueWithAndAwait();
            CommonCode.FunctionEndConsole();

            ExceptionInAsyncTask();
            CommonCode.FunctionEndConsole();

            ExceptionInAsyncVoid();
            CommonCode.FunctionEndConsole();
        }

        #endregion

        #region Topic 1: async void vs Task (fire and forget vs something you can wait for)

        /// <summary>
        /// Topic 1a - async void ("fire and forget").
        /// Problem: no Task comes back, so we can't await it or know when it finished.
        /// This is the same Issue 2 as the StartThreadAndDontWait example.
        /// Task.Delay(2000).Wait() is only a guess, to keep the console open long enough.
        /// Use async void only for event handlers (like a button click).
        /// </summary>
        private void CallAsyncVoidMethod()
        {
            CommonCode.Logger("Before Async thread");

            // Website to fetch
            var website = "http://www.google.co.in";

            // Download the string
            DownloadWebsiteVoid(website);

            // Log it
            CommonCode.Logger("After Async thread"); // prints BEFORE the download finishes
            Task.Delay(2000).Wait();
        }

        /// <summary>
        /// Topic 1b - async Task (something we CAN wait for).
        /// ASYNC: the method returns a Task straight away, so main is not blocked.
        /// downloadTask.Wait() then blocks main until it is done (like Join). Demo only:
        /// in real code you would write "await downloadTask" instead.
        /// </summary>
        private void CallAsyncTaskMethod()
        {
            CommonCode.Logger("Before TaskAsync thread");

            // Website to fetch
            var website = "http://www.google.co.in";

            // Download the string
            var downloadTask = DownloadWebsiteAsync(website);

            // Log it
            CommonCode.Logger("After TaskAsync thread"); // main is free while the download runs
            downloadTask.Wait();
        }

        /// <summary>
        /// async void: returns nothing, so the caller can't await it, can't catch its exceptions.
        /// </summary>
        private async void DownloadWebsiteVoid(string url)
        {
            var httpClient = new HttpClient();
            var result = await httpClient.GetStringAsync(url);

            // Log
            CommonCode.Logger($"Downloaded {url}. {result.Substring(0, 10)}");
            await Task.Delay(000);
        }

        /// <summary>
        /// async Task: returns a Task, so the caller CAN await it and catch its exceptions.
        /// </summary>
        private async Task DownloadWebsiteAsync(string url)
        {
            var httpClient = new HttpClient();
            var result = await httpClient.GetStringAsync(url);

            // Log
            CommonCode.Logger($"TaskAsync - Downloaded {url}. {result.Substring(0, 10)}");
        }

        #endregion

        #region Topic 2: Task.Run + await (this is how Tasks fix Issue 1 and Issue 2)

        /// <summary>
        /// Topic 2 - Task.Run + await.
        /// Task.Run runs the code on a ThreadPool thread (fixes Issue 1: threads are reused).
        /// await means "when the download is done, continue on the NEXT line" (fixes Issue 2):
        /// no Join, no polling, no callback. The code reads from top to bottom.
        /// task.Wait() at the end is only so the demo does not exit early.
        /// </summary>
        private void UseTaskRunAndAwait()
        {
            var task = Task.Run(async () =>
            {
                CommonCode.Logger("Before Task Async await thread");

                // Website to fetch
                var website = "http://www.google.co.in";

                // Download the string
                await DownloadWebsiteAsync(website);

                // Log it
                CommonCode.Logger("After Task Async await thread"); // continues here when the download is done
            });

            task.Wait();
        }

        #endregion

        #region Topic 3: What runs BEFORE the first await

        /// <summary>
        /// Topic 3 - An async method runs like a normal method, on the caller's thread,
        /// until it reaches the first await that is not finished yet.
        /// Look at the thread ids: "Before DoWork thread" and "Doing work for me" should be the SAME thread.
        /// After an await, the next line may run on a DIFFERENT thread.
        /// </summary>
        private void WhatRunsBeforeFirstAwait()
        {
            // Run some work to show the synchronous parts of the call
            Task.Run(async () =>
            {
                // Log it
                CommonCode.Logger($"Before DoWork thread");

                // Do work
                // This will return a Task and run the lines of code inside the method
                // up until the point at which the first await is hit
                var doWorkTask = DoSlowWorkAsync("me");

                // Await the task
                // The current thread is released here. We continue on the next line when the task is done.
                await doWorkTask;

                // Log it
                CommonCode.Logger($"After DoWork thread");

            }).Wait();

        }

        /// <summary>
        /// Does some work asynchronously for somebody.
        /// Task.Run puts the inner work on a ThreadPool thread. Task.Delay waits WITHOUT using a thread.
        /// </summary>
        /// <param name="forWho">Who we are doing the work for</param>
        /// <returns></returns>
        private static async Task DoSlowWorkAsync(string forWho)
        {
            // Log it
            CommonCode.Logger($"Doing work for {forWho}");

            // Start a new task (so it runs on a different thread)
            await Task.Run(async () =>
            {
                // Log it
                CommonCode.Logger($"Doing work on inner thread for {forWho}");

                // Wait 
                await Task.Delay(500);

                // Log it
                CommonCode.Logger($"Done work on inner thread for {forWho}");
            });

            // Log it
            CommonCode.Logger($"Done work for {forWho}");
        }

        #endregion

        #region Topic 4: Getting a result back (Task of T)

        /// <summary>
        /// Topic 4 - Getting a result from a Task.
        /// Way 1: Wait(), then .Result. This BLOCKS the thread.
        /// Way 2: "await" gives you the value on the next line, without blocking.
        /// (With raw threads there was no return value at all.)
        /// </summary>
        private void GetResultFromTask()
        {
            // Get the task
            var doWorkResultTask = DoSlowWorkAndReturnResultAsync("Return this");

            // Wait for it
            doWorkResultTask.Wait();

            // Get the result
            var doWorkResult = doWorkResultTask.Result;

            CommonCode.FunctionEndConsole();



            Task.Run(async () =>
            {
                var doWorkResult2 = await DoSlowWorkAndReturnResultAsync("Return this 2");

            }).Wait();
        }

        /// <summary>
        /// Does some work asynchronously for somebody, and returns a result.
        /// Task of string means "a promise of a string that will arrive later".
        /// </summary>
        /// <param name="forWho">Who we are doing the work for</param>
        /// <returns></returns>
        private static async Task<string> DoSlowWorkAndReturnResultAsync(string forWho)
        {
            // Log it
            CommonCode.Logger($"Doing work for {forWho}");

            // Start a new task (so it runs on a different thread)
            await Task.Run(async () =>
            {
                // Log it
                CommonCode.Logger($"Doing work on inner thread for {forWho}");

                // Wait 
                await Task.Delay(500);

                // Log it
                CommonCode.Logger($"Done work on inner thread for {forWho}");
            });

            // Log it
            CommonCode.Logger($"Done work for {forWho}");

            // Return what we received
            return forWho;
        }

        #endregion

        #region Topic 5: Consuming an async method (async is contagious)

        /// <summary>
        /// Topic 5 - How to call an async method.
        /// Way A: Wait() + .Result. Blocks the thread. Fine in a demo, risky in real apps
        ///        (it can freeze a UI app).
        /// Way B: be async yourself and await it. No blocking. This is the best way.
        /// That is why async is "contagious": the caller becomes async, and so does its caller...
        /// </summary>
        private void CallAsyncMethodTwoWays()
        {
            // Store the taks 
            var workResultTask = DoSlowWorkAndReturnResultAsync("Consume Wait");

            // Wait for it 
            workResultTask.Wait();

            // Get the result
            var workResult = workResultTask.Result;

            CommonCode.FunctionEndConsole();

            // Declare the result
            var workResultViaTask = default(string);

            // Store the taks 
            Task.Run(async () =>
            {
                // Get result
                workResultViaTask = await DoSlowWorkAndReturnResultAsync("Consume via Task");

            }).Wait();

        }

        #endregion

        #region Topic 6: ContinueWith vs await

        /// <summary>
        /// Topic 6 - ContinueWith is the old callback style (like the event examples in the thread lesson).
        /// The code after the work lives in a separate lambda, and it usually runs on a different thread.
        /// await does the same job, but the code stays on the next line and reads top to bottom.
        /// Compare the thread ids of the log lines to see the difference.
        /// </summary>
        private void CompareContinueWithAndAwait()
        {
            // Show ContinueWith typically changing thread ID's
            DoSlowWorkAsync("ContinueWith").ContinueWith(t =>
            {
                CommonCode.Logger("ContinueWith Complete");
            }).Wait();
        }

        #endregion

        #region Topic 7: Exceptions in async methods

        /// <summary>
        /// Topic 7a - async Task: the exception is stored INSIDE the Task (IsFaulted, Exception).
        /// It does NOT crash the caller. If nobody awaits the Task, nobody notices.
        /// If you await it, the exception is thrown again on the line with await.
        /// Here the throw happens before the first await, so the Task is already faulted.
        /// (If it threw AFTER an await, Exception would still be null at this point.)
        /// </summary>
        private void ExceptionInAsyncTask()
        {
            CommonCode.Logger("Before ThrowErrorAsync");

            var crashedTask = ThrowErrorAsync(true);

            // Did it crash?
            var isFaulted = crashedTask.IsFaulted;

            // The exception
            CommonCode.Logger(crashedTask.Exception.Message);

            CommonCode.Logger("After ThrowErrorAsync");
        }

        /// <summary>
        /// Topic 7b - async void: nothing can await it, so nothing can catch its exception.
        /// With a UI, the exception is posted back to the UI thread.
        /// Without one (like this console app), it is thrown on a ThreadPool thread and
        /// CRASHES THE APP. That is why we avoid async void. This is the last example for that reason.
        /// </summary>
        private void ExceptionInAsyncVoid()
        {
            CommonCode.Logger("Before ThrowErrorAsync");

            ThrowErrorInAsyncVoid(true);


            CommonCode.Logger("After ThrowErrorAsync");
        }

        /// <summary>
        /// Throws an exception inside a task
        /// </summary>
        /// <param name="throwBeforeAwait">Throws the exception before an await</param>
        /// <returns></returns>
        private static async Task ThrowErrorAsync(bool throwBeforeAwait)
        {
            if (throwBeforeAwait)
                throw new ArgumentException("Oopps");

            await Task.Delay(1);

            throw new ArgumentException("Oopps");
        }

        /// <summary>
        /// Throws an exception inside a void async before awaiting
        /// </summary>
        /// <param name="throwBeforeAwait">Throws the exception before an await</param>
        /// <returns></returns>
        private static async void ThrowErrorInAsyncVoid(bool throwBeforeAwait)
        {
            if (throwBeforeAwait)
                throw new ArgumentException("Oopps");

            await Task.Delay(1);

            throw new ArgumentException("Oopps");
        }

        #endregion
    }
}