# Tasks, async and await

Code: `TaskLearning.cs`. In every console line, the number in `[ ]` is the thread id. `[1]` is the main thread.

This lesson continues the Threads lesson. If you have not read it, the short version is:

- **Issue 1:** threads are expensive to create.
- **Issue 2:** it is hard to continue *after* a thread has finished. With raw threads you can block (`Join`), poll in a loop, or scatter your code into callbacks that run on the wrong thread.

---

## What is a Task?

A **Task** is a promise that some work will finish later. It is an object you can hold, pass around, wait for, and ask "are you done? what was the result? did it fail?".

- A Task is **not** a thread. Some Tasks use a thread (`Task.Run` uses a ThreadPool thread). Some use none while waiting (`Task.Delay`, a network call).
- A Task has a status (running, completed, faulted, canceled), an optional **result**, and an optional **exception**.

**Kitchen analogy:** you order at the counter and get a **buzzer** (the Task). You are free to sit down and do other things. When the buzzer rings, the food is ready. You never stand at the counter staring at the kitchen.

---

## How Tasks fix the two thread issues

| Thread problem | How Tasks help |
|---|---|
| **Issue 1:** new threads are expensive | `Task.Run` runs the work on the **ThreadPool**, so threads are reused. |
| **Issue 2:** can't resume cleanly after the work is done | `await` means "continue on the **next line** when the work is done", without blocking and without a callback. |
| No return value | `Task<T>` carries a result. `var x = await SomeAsync();` |
| Exceptions can't be caught by the caller | The exception is stored in the Task and **re-thrown when you await it**. |
| Callback code is split up | The code stays in order, top to bottom. |

Compare with the thread examples:

| Way to "continue after the work" | Main thread blocked? | Code stays in order? |
|---|---|---|
| `Join` (Threads, Example 3) | Yes | Yes |
| Event callback (Threads, Examples 5 and 6) | No | **No** (split into lambdas) |
| **`await`** | **No** | **Yes** |

`await` is the first option that gives you both.

---

## What do `async` and `await` mean?

- **`async`** does not change the method's signature (that is why an interface can't say `async`). It only tells the compiler: "rewrite this method so it can pause at an `await` and come back later."
- **`await`** means: "if this work is not finished yet, **release this thread** and give a Task back to my caller. When the work is finished, come back and continue on the next line."

**Kitchen:** `await` is "I'll go sit down. Call me when the buzzer rings", not "I'll stand here until it's ready".

### What happens during an async call

1. The method runs like a **normal method, on the caller's thread**, until it reaches the first `await` that is not finished yet.
2. At that `await`, the thread is released, and the Task is returned to the caller. From the caller's point of view, the method has "returned".
3. Behind the scenes, C# saves everything the method needs: local variables, parameters, `this`, and the contexts. This is stored on the heap.
4. When the awaited work is done, C# restores all of it, and the method continues on the next line as if it never left.

Important: **`await` itself does not create a thread.** The work you await decides that. `Task.Run` uses a pool thread. `Task.Delay` and network calls use no thread while waiting.

### Which thread continues after the `await`?

- If the thread has a **synchronization context** (for example a UI thread), the code after `await` goes **back to that thread**. That is why you can update the screen after an `await` in a UI app.
- If there is **no** synchronization context (a console app), the code after `await` runs on **any ThreadPool thread**. There is **no guarantee** it is the same thread as before. It can change after every `await`.
- `ConfigureAwait(false)` means "I don't need to go back to the original thread". It skips the work of switching back, which saves a little time. It is mostly used in library code.

---

## Walkthrough of the examples

> I have not run these. Run them yourself and compare the thread ids. What matters is **which lines share a number**. The network examples need internet access.

### Topic 1: `async void` vs `async Task`

**`CallAsyncVoidMethod`**: calls an `async void` method.

- It returns nothing, so you can't `await` it or know when it finished. "After Async thread" prints *before* the download is done.
- It is the same problem as the `StartThreadAndDontWait` example: fire and forget, no way to continue afterwards.
- `Task.Delay(2000).Wait()` is only a guess to keep the console open.
- Use `async void` only for event handlers (like a button click).

**`CallAsyncTaskMethod`**: calls an `async Task` method.

- You get a Task back straight away, so main is **not blocked** and prints "After TaskAsync thread" while the download runs.
- `downloadTask.Wait()` then blocks main until it is done, like `Join`. This is for the demo only. In real code you would write `await downloadTask`.

### Topic 2: `Task.Run` + `await`

**`UseTaskRunAndAwait`**: this is the fix for both thread issues.

- `Task.Run` runs the code on a ThreadPool thread (**Issue 1**).
- `await` continues on the next line when the download is done (**Issue 2**). No `Join`, no polling, no callback.
- `task.Wait()` at the end only stops the console demo from exiting early.

### Topic 3: what runs before the first `await`

**`WhatRunsBeforeFirstAwait`**: shows that an async method starts like a normal method.

Illustrative output (ids will differ on your machine):

```
Before DoWork thread [12]
Doing work for me [12]                      same thread: this part is synchronous
Doing work on inner thread for me [14]      Task.Run moved the inner work to a pool thread
Done work on inner thread for me [14]
Done work for me [14]                       after await: may be a different thread
After DoWork thread [14]
```

- "Before DoWork thread" and "Doing work for me" share a thread, because nothing was awaited yet.
- After an `await`, the next line may be on a **different** thread.

### Topic 4: getting a result back

**`GetResultFromTask`**

- `Task<string>` means "a promise of a string that will arrive later".
- `Wait()` then `.Result` **blocks** the thread to get the value.
- `await` gives you the value on the next line **without blocking**.
- With raw threads there was no return value at all.

### Topic 5: consuming an async method

**`CallAsyncMethodTwoWays`**: two ways to call an async method.

- **Way A:** `Wait()` + `.Result`. It blocks the thread. It is fine in a demo, but risky in real apps. In a UI app it can freeze the screen or even deadlock.
- **Way B:** be async yourself and `await`. No blocking. This is the best way.
- That is why async is **"contagious"**: the caller becomes async, and so does *its* caller, all the way up.

### Topic 6: `ContinueWith` vs `await`

**`CompareContinueWithAndAwait`**

- `ContinueWith` is the old **callback style**, like the event examples in the Threads lesson. The code after the work lives in a separate lambda, and it usually runs on a different thread.
- `await` does the same job, but the code stays on the next line.

### Topic 7: exceptions

**`ExceptionInAsyncTask`** (`async Task`)

- The exception does **not** crash the caller. It is stored in the Task (`IsFaulted`, `Exception`).
- If nobody awaits the Task, **nobody notices** the failure.
- If you `await` it, the exception is thrown again on the line with `await`, so a normal `try/catch` works.
- In this example the throw happens *before* the first `await`, so the Task is already faulted when we read it. If it threw *after* an `await`, `Exception` would still be `null` at that moment because the Task hasn't finished.

**`ExceptionInAsyncVoid`** (`async void`)

- Nothing can await it, so nothing can catch the exception.
- With a UI, the exception is posted back to the UI thread.
- With no synchronization context (this console app), it is thrown on a ThreadPool thread and **crashes the app**. That is expected here, and it is why this example is last.

**Kitchen:** with an `async Task`, a burnt dish comes back through the buzzer as a note: "there was a problem". If you never check the buzzer, you never find out. With `async void` there is no buzzer at all, so when something goes wrong nobody is told, and the whole kitchen shuts down.

---

## Summary

| Example | What it shows | Blocks a thread? |
|---|---|---|
| `CallAsyncVoidMethod` | `async void`: can't know when it finishes (Issue 2 again) | No (but the demo guesses with a delay) |
| `CallAsyncTaskMethod` | `async Task`: you get a Task back and main is free | Only at `Wait()` (demo) |
| `UseTaskRunAndAwait` | `Task.Run` + `await`: fixes Issues 1 and 2 | Only at `Wait()` (demo) |
| `WhatRunsBeforeFirstAwait` | Code runs normally until the first `await` | No |
| `GetResultFromTask` | `Task<T>` returns a result | `.Result`: yes. `await`: no |
| `CallAsyncMethodTwoWays` | Be async yourself, async is contagious | `Wait()`: yes. `await`: no |
| `CompareContinueWithAndAwait` | `ContinueWith` (callback) vs `await` | Only at `Wait()` (demo) |
| `ExceptionInAsyncTask` | Exceptions live inside the Task | No |
| `ExceptionInAsyncVoid` | `async void` exception crashes the app | No |

**Rules of thumb**
1. Return `Task` or `Task<T>`, not `void` (except for event handlers).
2. `await` instead of `.Wait()` or `.Result`.
3. Be async all the way up the call chain.
4. Don't assume which thread runs the code after an `await`.
5. `await` the Task, or its exception disappears.

> **Note on the demo:** all the `.Wait()` calls in this class exist only because a console demo has no async `Main`. In a real app you would use `await` instead.