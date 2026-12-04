public static class Database 
{
    public static readonly string Path =
         "Data source=" + (Environment.GetEnvironmentVariable("DB_PATH") ?? @"D:\ticketrush.db");

}