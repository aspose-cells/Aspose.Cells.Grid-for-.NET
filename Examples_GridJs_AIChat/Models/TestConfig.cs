using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;

namespace Aspose.Cells.GridJsDemo.Models
{
    public class TestConfig
    {
        /// <summary>
        /// the directory which contains workbook files
        /// </summary>
       internal static String ListDir = Path.Combine(Directory.GetCurrentDirectory(), "wb");
        /// <summary>
        /// temp directory to store file cache
        /// </summary>
       internal static String TempDir =  Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "grid_cache")).FullName;
       internal static String UploadDir = Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "uploads")).FullName;
    }
    public class AwsConfig
    {
        public static RegionEndpoint RegionEndpoint = RegionEndpoint.GetBySystemName("YourRegion");
        public static BasicAWSCredentials Credentials = new BasicAWSCredentials("YourAccessKey", "YourSecretkey");
        public static AmazonS3Client client = new AmazonS3Client(Credentials, RegionEndpoint);
        public static String bucketName = "YourBucketName";
    }
}
