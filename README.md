# Async Learning (C#)

A step-by-step way to understand **synchronous code**, **threads**, **tasks**, **async** and **await** in C#. Each lesson has runnable code, and the Thread and Task lessons have a README that explains the code in plain words, with a kitchen analogy and the technical detail.

## Start here

| # | Lesson | What you will learn | README | Code |
|---|---|---|---|---|
| 1 | **Synchronous** | The starting point: code that waits for each step to finish before the next one | - | [Synchronous.cs](AsyncLearningComplete/Synchronous/Synchronous.cs) |
| 2 | **Thread** | What a thread is, why threads cause problems, and why we needed something better | [Thread/README.md](AsyncLearningComplete/Thread/README.md) | [ThreadLearning.cs](AsyncLearningComplete/Thread/ThreadLearning.cs) |
| 3 | **Task** | How `Task`, `async` and `await` fix those problems | [Task/README.md](AsyncLearningComplete/Task/README.md) | [TaskLearning.cs](AsyncLearningComplete/Task/TaskLearning.cs) |

Read them **in this order**. Each lesson builds on the one before it.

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

## Solution layout

```
AsyncLearningComplete.sln
├── README.md                          <- this index (Solution Items)
└── AsyncLearningComplete/             <- the project
    ├── Program.cs
    ├── Shared/
    │   └── CommonCode.cs              <- Logger and separator helpers used by every lesson
    ├── Synchronous/
    │   └── Synchronous.cs
    ├── Thread/
    │   ├── README.md
    │   └── ThreadLearning.cs
    └── Task/
        ├── README.md
        └── TaskLearning.cs
```

> The links above assume this README sits next to the `.sln` file and the project is in the `AsyncLearningComplete/` folder. If your `.sln` and project share one folder, remove the `AsyncLearningComplete/` part from each link.

## How to run

Every lesson prints messages with the **thread id** in brackets, for example `Inside First thread [13]`. Watching which lines share a number is how you see which thread ran what.

They use a small helper in `Shared/CommonCode.cs`:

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
new ThreadLearning().CallThreadLearningMethods();
// new TaskLearning().CallTaskLearningMethods();
```

Notes:
- The code uses the default `using`s of a .NET 6 or newer project (implicit usings). If a type is not found, add the matching `using`, such as `using AsyncLearningComplete.Shared;` for `CommonCode`.
- The **last example** of the Task lesson (`ExceptionInAsyncVoid`) is **expected to crash** the app. That is the lesson. Run the Task lesson on its own, or comment that call out if you want to run anything after it.
- Some Task examples download a web page, so they need internet access.

## Tips for Visual Studio

- `Ctrl+M, Ctrl+O` collapses every `#region`, so you see only the example titles. `Ctrl+M, Ctrl+L` expands them again.
- Hover over a method name to read its short summary.
- To see the lesson READMEs in Solution Explorer, right-click the folder and choose **Add → Existing Item**, or turn on **Show All Files**.