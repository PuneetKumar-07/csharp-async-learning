namespace AsyncLearningComplete.Shared
{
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
}
