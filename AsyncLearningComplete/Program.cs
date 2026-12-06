// See https://aka.ms/new-console-template for more information
using AsyncLearningComplete;
using AsyncLearningComplete.Shared;
using AsyncLearningComplete.Synchronous;

CommonCode.Logger("Hello, World!");

var runThreadlearning = false;
var runSyncLearning = false;
var runTaskLearning = true;

if (runThreadlearning)
    new ThreadLearning().CallThreadLearningMethods();

if (runSyncLearning)
    new Synchronous().CallSynchronousLearningMethod();

if (runTaskLearning)
    new TaskLearning().CallTaskLearningMethods();


Console.ReadLine();
