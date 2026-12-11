using System.Reflection;

if(args.Length!=1)throw new ArgumentException("One historical test class name is required.");
var assembly=Assembly.Load("Anam.Tests");
var type=assembly.GetType("Anam.Tests."+args[0],true)!;
var method=type.GetMethod("RunAllAsync",BindingFlags.Public|BindingFlags.Static)??type.GetMethod("RunAll",BindingFlags.Public|BindingFlags.Static)??throw new ArgumentException("No regression entry point.");
var result=method.Invoke(null,method.GetParameters().Select(p=>p.HasDefaultValue?p.DefaultValue:throw new ArgumentException("Required test parameter.")).ToArray());
return result is Task<int> task?await task:(int)result!;
