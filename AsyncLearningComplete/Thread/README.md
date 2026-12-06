# Thread Learning: what is a thread, and what are the issues with threads?

[← Back to the index](../../README.md) · Next lesson: [Tasks, async and await](../Task/README.md)

Code: `ThreadLearning.cs`. In every console line, the number in `[ ]` is the thread id (`Thread.CurrentThread.ManagedThreadId`). `[1]` is the main thread. The same number means the same thread.

---

## Before we start: Synchronous vs Asynchronous

| | Meaning | Kitchen |
|---|---|---|
| **Synchronous** | Start something and **wait** until it is finished. Then do the next thing. | Put the rice on, stand and wait until it is done, then chop the vegetables. |
| **Asynchronous** | Start something and **do not wait**. Carry on with other work. | Put the rice on, and chop the vegetables while it cooks. |

- Asynchronous does **not** mean "at the same time". It means **not waiting**.
- In code, "not waiting" means **not blocking a thread** while something slow is happening.
- **Threads are asynchronous by nature.** When you call `Start()`, the calling thread does not wait for the new thread. You can see this in Example 2: "After First Thread" prints *before* "Inside First thread".
- Not waiting sounds great, but it creates a question: **how do we continue once the work is done?** That is Issue 2 below.

---

## Part 1: What is a thread?

### Technical

- When your program runs, the OS creates a **process**. A process owns memory (the heap), files and handles.
- A **thread** is the smallest unit of execution the OS can schedule on a CPU core: one independent path of code execution inside a process.
- Every process starts with **one** thread, the **main thread**. That is the `[1]` in the output.
- A thread **owns**: its own **stack** (local variables and call chain, about 1 MB reserved) and its own CPU registers and program counter.
- Threads of the same process **share**: the heap (objects), static fields and files. Sharing is powerful but dangerous (race conditions).
- The OS scheduler gives each thread a small time slice and switches between them. That switch is a **context switch**, and it costs CPU time.
- Thread states used here:
  - **Running**: executing on a core.
  - **WaitSleepJoin**: blocked by `Thread.Sleep()` or `Join()`. It uses no CPU, but it still holds its ~1 MB stack and can do no other work.

### Kitchen analogy

| Real thing | Kitchen |
|---|---|
| Process | The whole kitchen. Fridge, stove and ingredients are shared (the heap). |
| Thread | One cook. Own cutting board and notepad (stack), same fridge and stove. |
| Main thread | You, the head cook who was there from the start. |
| `new Thread` | Hiring a new cook (time and salary: memory plus OS effort). |
| Race condition | Two cooks grab the same pan or salt the same pot at once. |
| Context switch | 4 burners (CPU cores) and 20 cooks: they take turns. |
| ThreadPool | A standing team of cooks who take tickets from a rail. |

---

## Part 2: The two issues with threads

### Issue 1: Threads are expensive to make

- **Technical:** `new Thread()` makes the OS create a kernel thread and reserve about 1 MB of stack. Creating and destroying threads takes time, and many threads mean many context switches.
- **Kitchen:** hiring and training a brand new cook for every order, then firing them after one dish.
- **Solution:** the **ThreadPool** (Example 1).

### Issue 2: It is not natural to resume after a thread has finished

- **Technical:** you start work on another thread and want the next line of code to run *after* that work is done. A `Thread` has no return value, no "continue with" feature, and exceptions inside it cannot be caught by the code that started it. Options: (a) block with `Join`, (b) poll with a loop, (c) callback or event.
- **Kitchen:** a helper boils the rice and you want to plate it when it is ready. You can stare at the pot (block), keep peeking (poll), or say "ring the bell when done" (callback). With the callback, the plating steps end up away from your own recipe.
- The ThreadPool does **not** solve Issue 2 (Examples 2 to 6).

---

## Examples

> The thread ids below come from an earlier run, before `ThreadPoolReusesThreads` was moved to the start. Your ids will be different now. What matters is *which lines share a number*.

### Example 1: `ThreadPoolReusesThreads` (solves Issue 1)

Runs 5 small jobs two ways. Part A uses a brand new `Thread` per job. Part B uses `ThreadPool.QueueUserWorkItem`. It prints how many different threads were used and the time taken.

Typical output (illustrative, not from a real run; ids and ms will differ):

```
Before ThreadPool example [1]
New Thread job 1 [18]          every job gets a different, brand-new thread
New Thread job 2 [19]
New Thread job 3 [20]
New Thread job 4 [21]
New Thread job 5 [22]
new Thread: 5 jobs, 5 different threads created, 4 ms
ThreadPool job 1 [23]          a pool worker takes the job...
ThreadPool job 2 [23]          ...and the SAME worker is reused for the next ones
ThreadPool job 3 [23]
ThreadPool job 4 [23]
ThreadPool job 5 [23]
ThreadPool: 5 jobs, 1 different threads used, 0 ms
```

Key line: 5 jobs = 5 threads with `new Thread`, versus about 1 thread with the pool. The pool may use 1 or 2 threads, but almost always far fewer than the number of jobs. Timing varies a lot between runs.

**Technical**
- The .NET runtime creates the ThreadPool for your process. It starts with a small number of workers (by default about one per CPU core) and adds more only when the job queue backs up.
- `QueueUserWorkItem` puts your job in a queue and returns immediately. An idle worker takes it. When the job ends, the thread is **not** destroyed; it waits for the next job. This avoids repeated thread creation, the ~1 MB stack, startup and teardown, and it avoids hundreds of threads fighting for the CPU.
- Pool threads are **background** threads: they do not keep the process alive. If `Main()` ends, the process exits even if pool jobs are running.
- Pool threads are meant for **short** jobs. Blocking them for long (long `Sleep`, `Join`, waiting on I/O) leaves the pool without free workers, and it then adds new ones slowly (thread starvation).
- `ManualResetEventSlim`: `Wait()` blocks the caller until another thread calls `Set()`. It is used only so the demo waits for each job before queuing the next, which makes a fair comparison with Part A.
- A plain `List<int>` is safe here only because jobs run one at a time and `Join()`/`Wait()` make the main thread see the worker's writes. With jobs running at the same time you would need a lock.
- `var jobNumber = i;` copies the loop variable so each lambda keeps its own number. A lambda captures the variable, not its value at that moment.

**Kitchen:** instead of hiring and training a new cook for every order and firing them after one dish (Part A), the restaurant keeps a team of cooks on standby. An order goes on the ticket rail (the queue), a free cook takes it, cooks it, then waits for the next ticket (Part B).

**What it does not solve:** in Part B, to know a job is finished we used `finished.Wait()`, which blocks the main thread again. Threads are cheap now, but we still have the same bad options (block, poll, callback) to resume after the work is done.

---

### Example 2: `StartThreadAndDontWait` (exposes Issue 2)

Start a thread and let it run in parallel with the caller.

Output:

```
Before First Thread [1]
After First Thread [1]       main thread did NOT wait
Inside First thread [13]     ~500ms later, a DIFFERENT thread ran this
```

**Technical**
- `new Thread(...)` only creates the thread object. The real OS thread starts at `.Start()`.
- `Start()` returns immediately. Now there are two threads: main moves to the next line while the new thread runs the lambda. Which line runs first is decided by the OS scheduler, not by code order.
- The lambda is a delegate (`ThreadStart`): the entry method of the new thread.
- `Thread.Sleep(500)` puts that thread in WaitSleepJoin for 500 ms. It simulates slow work (for example a network call).
- A thread made with `new Thread` is a **foreground** thread: the process will not exit until it finishes.
- The final `Thread.Sleep(1000)` is only a **guess** so this example's output does not mix with the next one. It is not a real "wait until finished".

**Kitchen:** you tell a helper "go boil the rice" and walk away. You do not know when it will be ready, so you guess ("about a minute...").

**Solves Issue 2?** No. After `Start()` there is no way to run something once the thread is done.

---

### Example 3: `WaitForThreadWithJoin` (Issue 2, way a: block with `Join`)

Output:

```
Before Blocking Thread [1]
Inside Blocking thread [14]    the worker does its job
After Blocking Thread [1]      main resumes ONLY after the worker is done
```

**Technical**
- `Join()` puts the calling thread (main) in WaitSleepJoin until the other thread ends. The OS will not schedule it again until then.
- The "After" line runs on the original thread. That is the resume we wanted. But main did **nothing** for 500 ms. We paid for a second thread and then stopped the first one. The total time is the same as doing the work directly on main, plus overhead.
- In a real app: a UI thread freezes ("Not Responding"); a web server thread cannot serve other requests; with many requests you run out of threads (thread starvation).

**Kitchen:** you put the rice on with a helper, then stand frozen in front of the pot until it is done. You did not need a helper at all, and you prepare no other order meanwhile.

**Solves Issue 2?** Partly. The order is right, but the caller is wasted.

---

### Example 4: `KeepCheckingUntilThreadFinishes` (Issue 2, way b: keep checking a flag)

Output:

```
Before Polling Thread [1]
Polling... [1]                 main starts asking "done yet?"
Inside Polling thread [15]     the worker only just started
Polling... [1]  (6 more)       7 "Polling..." lines in total, all on main
After Polling Thread [1]       the worker set the flag, main exits the loop
```

The first "Polling..." appears *before* "Inside Polling thread": starting a thread takes a moment, which is another sign that threads are not free.

**Technical**
- `isWorkDone` looks like a local variable, but the lambda uses it, so the compiler creates a **closure**: the variable moves into a hidden class on the heap, and both threads access the same variable.
- The main thread is still stuck, can do no other work, and wakes every ~50 ms for nothing. That wastes CPU and causes extra context switches.
- Trade-off: poll every 1 ms burns CPU; poll every 1 s notices completion up to 1 s late. There is no "right" interval.
- **Race / memory visibility:** two threads share a plain `bool` with no synchronisation. The JIT or CPU may cache the value, so the loop might never see the change. A correct version needs `volatile`, `Volatile.Read/Write` or a lock.

**Kitchen:** instead of staring at the pot you walk over every few seconds and ask "ready yet?". You still cannot focus on other work and you waste energy. Peek too often and you are exhausted; too rarely and the rice is overcooked.

**Solves Issue 2?** No.

---

### Example 5: `NotifyWhenDoneUsingEvent` (Issue 2, way c: callback via event)

**The idea:** do not wait. Tell the worker "when you finish, run this code".

Output:

```
Before Eventbased Thread [1]
After Eventbased Thread [1]                main did NOT wait. Free!
Inside Eventbased thread [16]
Eventbased Thread callback complete [16]   <- the callback ran on [16], NOT on [1]
```

**The issue: it loses the calling thread**

- Thread `[1]` started the work, but thread `[16]` runs the code that comes *after* it.
- The callback is not run by main. The worker finishes its job and then runs the callback itself, on its own thread.
- So the thread that started the work never gets to continue with the result. We lost it.

**Why this matters**

1. **Some code only works on a specific thread.** For example, UI controls can only be changed from the UI thread. A callback running on the worker would throw an exception.
2. **The code is split in two.** The "after" step is in a lambda somewhere else, not on the next line. With 3 dependent steps you get callbacks inside callbacks ("callback hell").
3. **Errors are lost.** An exception in the worker or the callback cannot be caught by the code that started it. It crashes the process.
4. **No return value.** The result has to be stored in a shared variable.

**Compare with Example 3 (`Join`):**

| | Main thread blocked? | Continues on main thread? |
|---|---|---|
| `Join` (Example 3) | Yes | Yes |
| Event callback (Example 5) | No | **No** |

With raw threads you can have one or the other, never both: either you block the caller, or you lose it. That is Issue 2.

**Kitchen:** you tell the helper "ring the wall bell when the rice is ready". You are free to do other things (good!). But when the bell rings, the **helper** does the plating, not you. And the plating steps are on a note by the bell instead of in your recipe.

**Also note:** the event is `static`, so handlers pile up. Calling this method twice would run the callback twice the second time.

**Solves Issue 2?** Partly. The caller is not blocked, but we lose the calling thread.

---

### Example 6: `NotifyWhenDoneUsingCallbackParameter` (Issue 2, callback as a parameter)

Output:

```
Before Eventbased by method Thread [1]
After Eventbased by method Thread [1]                  main is free
Inside Event thread method [17]
Eventbased by method Thread callback on complete [17]  again on the worker
```

**Technical**
- The lambda passed in becomes an `Action` delegate (a reference to a piece of code). It is **not** run now, only handed over.
- `RunWorkThenCallBack` starts a thread and returns immediately. When the work is done, the worker calls `completed()`.
- Improvement over Example 5: no global state, each call has its own callback, nothing accumulates.
- Same remaining issues: the continuation is a lambda and not the next line; it runs on the worker, not on main; exceptions cannot be caught by the caller; no return value; no cancellation; chaining steps means nesting callbacks.

**Kitchen:** instead of a shared wall bell, you hand the helper a sticky note: "when the rice is ready, do THIS". Cleaner, but what happens next is still on a separate note, and the helper is the one who acts on it.

**Solves Issue 2?** A little better than Example 5, but the core problems remain.

---

## Summary

| # | Example | Sync or async? | Issue | Caller blocked? | Resumes on main? | Result |
|---|---|---|---|---|---|---|
| 1 | ThreadPool | n/a (demo waits) | Issue 1 (**solves it**) | Demo waits | n/a | Threads reused. Issue 2 remains. |
| 2 | StartThreadAndDontWait | Async | Exposes Issue 2 (and 1) | No | No "after" step | Can't know when it finished |
| 3 | Blocking (`Join`) | **Sync** | Issue 2 | **Yes** | Yes | Works, wastes a thread |
| 4 | Polling | Sync-like (main stays busy asking) | Issue 2 | **Yes** (loop) | Yes | CPU waste, unsafe flag |
| 5 | Event callback | Async | Issue 2 | No | **No** (worker) | Code split up, thread lost |
| 6 | Callback method | Async | Issue 2 | No | **No** (worker) | Cleaner, same core problems |

**Conclusion:** Issue 1 is solved by the ThreadPool. Issue 2 is still unsolved with raw threads: we must choose between blocking, polling, or scattered callbacks that run on the wrong thread.

---

## Visual Studio tips

- `Ctrl+M, Ctrl+O`: collapse everything to the `#region` titles. `Ctrl+M, Ctrl+L`: expand all.
- Hover over a method name to see its short `///` summary (issue and whether it solves it).