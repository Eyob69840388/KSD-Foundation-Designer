// Batch 11A defect fix: the shared sample projects (Samples.Test / Samples.Prod) hold one SQLite connection each, and
// Microsoft.Data.Sqlite connections are not thread-safe. Parallel test classes reading the same store intermittently threw
// NullReferenceException in SqliteConnection.RemoveCommand. The application uses a store from the UI thread only.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
