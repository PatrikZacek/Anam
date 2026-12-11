using Anam.Experiments;
if(args.Length!=6)throw new ArgumentException("variant seed first-mask second-mask fresh-output expected-version");
if(args[5]!="ANAM-007G-v1")throw new ArgumentException("Explicit version required");
Experiment007GCaseRunner.Run(args[0],int.Parse(args[1]),byte.Parse(args[2]),byte.Parse(args[3]),args[4]);
