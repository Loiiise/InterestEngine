using InterestEngine.ConsoleApp;

// Everything happens in ConsoleApplication, which the tests run whole, in memory; this only connects it to the real
// console, folder, clock and Ctrl+C.
using var environment = ConsoleEnvironment.System();
return await ConsoleApplication.RunAsync(args, environment);
