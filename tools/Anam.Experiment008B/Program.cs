using Anam.Experiments;
try {
    if(args.Length==2 && args[0]=="schedules"){foreach(int seed in Enumerable.Range(800100,40))Experiment008BSchedule.Verify(seed);Experiment008BStudy.ExportSchedules(args[1]);return 0;}
    if(args.Length==3 && args[0]=="seed"){Experiment008BStudy.RunSeed(int.Parse(args[1]),args[2]);return 0;}
    Console.Error.WriteLine("Usage: schedules NEW_FILE | seed REGISTERED_SEED NEW_DIRECTORY");return 2;
} catch(Exception error){Console.Error.WriteLine(error);return 1;}
