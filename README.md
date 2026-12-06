# Async Learning (C#)

A step-by-step way to understand **threads**, **tasks**, **async** and **await** in C#. Each lesson has runnable code and a README that explains it in plain words, with a kitchen analogy and the technical detail.

## Start here

| # | Lesson | What you will learn | README | Code |
|---|---|---|---|---|
| 1 | **Threads** | What a thread is, why threads cause problems, and why we needed something better | [Threads/README.md](Threads/README.md) | [ThreadLearningAdvanced.cs](Threads/ThreadLearningAdvanced.cs) |
| 2 | **Tasks, async and await** | How `Task`, `async` and `await` fix those problems | [Tasks/README.md](Tasks/README.md) | [TaskLearning.cs](Tasks/TaskLearning.cs) |

Read them **in this order**. Lesson 2 builds on lesson 1.

## The story in 30 seconds

1. **Synchronous** means start something and wait for it. **Asynchronous** means start something and don't wait.
2. **Threads** let us run work without waiting, but they have two problems:
   - **Issue 1:** they are expensive to create. The **ThreadPool** fixes this by reusing threads.
   - **Issue 2:** it is hard to continue *after* the work finishes. We can block (`Join`), poll in a loop, or use callbacks that run on the wrong thread. The ThreadPool does **not** fix this.
3. A **Task** is a promise of future work. With **`await`** you continue on the next line when the work is done, without blocking and without callbacks. It also carries a return value and an exception.

## Quick glossary

| Word | Simple meaning |
|---|---|
| Thread | One path of code execution. The main thread is `[1]`. |
| ThreadPool | A team of ready-made threads that are reused. |
| Blocking | A thread is stuck waiting and can do nothing else. |
| Callback | "Run this code when you are done." |
| Task | An object that stands for work that will finish later. Not a thread. |
| `async` | Tells the compiler the method can pause at an `await`. |
| `await` | "Release this thread and continue on the next line when the work is done." |

## Project layout

```
AsyncLearningComplete/
├── README.md                      <- this index
├── Threads/
│   ├── README.md                  <- thread lesson
│   └── ThreadLearningAdvanced.cs
└── Tasks/
    ├── README.md                  <- task lesson
    └── TaskLearning.cs
```

## How to run

Both lessons print messages with the **thread id** in brackets, for example `Inside First thread [13]`. Watching which lines share a number is how you see which thread ran what.

They use a small helper called `CommonCode` (shared by both lessons):

```csharp
public class CommonCode
{
    public static void FunctionEndConsole()
    {
        Console.WriteLine("---------------------------------------------");
    }

    public static void Logger(string message)
    {
        Console.WriteLine($"{message} [{Thread.CurrentThread.ManagedThreadId}]");
    }
}
```

In `Program.cs`, call the lessons one at a time:

```csharp
new ThreadLearningAdvanced().CallThreadLearningMethods();
// new TaskLearning().CallTaskLearningMethods();
```

Notes:
- The code uses the default `using`s of a .NET 6 or newer project (implicit usings). If a type is not found, add the matching `using`, and add `using AsyncLearningComplete.Shared;` if your `CommonCode` lives in that namespace.
- The **last example** of the Task lesson (`ExceptionInAsyncVoid`) is **expected to crash** the app. That is the lesson. Run the Task lesson on its own, or comment that call out if you want to run anything after it.
- Some Task examples download a web page, so they need internet access.

## Tips for Visual Studio

- `Ctrl+M, Ctrl+O` collapses every `#region`, so you see only the example titles. `Ctrl+M, Ctrl+L` expands them again.
- Hover over a method name to read its short summary.
- To see the markdown files in Solution Explorer, use **Add → Existing Item** on the project, or turn on **Show All Files**.