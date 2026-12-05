namespace Service.Interfaces
{
    public interface IFileStorage
    {
        /// Saves the stream under a generated name and returns the PUBLIC relative url, e.g. /uploads/products/3f2a...c1.jpg
        Task<string> SaveAsync(Stream content, string extension, string folder, CancellationToken cancellationToken = default);

        /// Best effort: never throws if the file is already gone.
        Task DeleteAsync(string relativeUrl, CancellationToken cancellationToken = default);
    }
}
