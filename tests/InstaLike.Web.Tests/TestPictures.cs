using System.IO;

namespace InstaLike.Web.Tests
{
    /// <summary>
    /// Pictures embedded from the Assets folder into the test assembly.
    /// </summary>
    internal static class TestPictures
    {
        /// <summary>
        /// A real JPEG photo.
        /// </summary>
        public static byte[] GrumpyCat { get; } = ReadTestPicture("grumpy_cat.jpg");

        private static byte[] ReadTestPicture(string fileName)
        {
            using var resource = typeof(TestPictures).Assembly.GetManifestResourceStream(fileName)
                ?? throw new FileNotFoundException("The picture is not embedded in the test assembly.", fileName);
            using var content = new MemoryStream();
            resource.CopyTo(content);

            return content.ToArray();
        }
    }
}
