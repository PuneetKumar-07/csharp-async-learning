using AsyncLearningComplete.Shared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace AsyncLearningComplete.Synchronous
{
    public class Synchronous
    {

        public void CallSynchronousLearningMethod()
        {
            GetDataSynchronous();
            CommonCode.FunctionEndConsole();
        }

        private void GetDataSynchronous()
        {
            // Log it
            CommonCode.Logger("Before sync thread");

            // Website to fetch
            var website = "http://www.google.co.in";

            // Download the string
            WebDownloadString(website);

            // Log it
            CommonCode.Logger("After sync thread");
        }

        /// <summary>
        /// Downloads a string from a website URL sychronously
        /// </summary>
        /// <param name="url">The URL to download</param>
        private void WebDownloadString(string url)
        {
            // Synchronous pattern
            var webClient = new WebClient();
            var result = webClient.DownloadString(url);

            // Log
            CommonCode.Logger($"Downloaded {url}. {result.Substring(0, 10)}");
        }

    }
}
