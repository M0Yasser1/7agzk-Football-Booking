namespace Project_MVC.Services
{
    public class ServiceResult
    {
        public bool Succeeded { get; private init; }
        public string? Error { get; private init; }
        public int? Id { get; private init; }

        public static ServiceResult Ok(int? id = null) => new() { Succeeded = true, Id = id };
        public static ServiceResult Fail(string error) => new() { Succeeded = false, Error = error };
    }
}
