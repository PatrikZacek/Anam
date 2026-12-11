using Anam.ContextLearning.Tests;
return args.Length == 2 && args[0] == "budget" ? ContextBudgetValidation.Run(args[1]) : ContextValidation.Run(args);
