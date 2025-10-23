using System;

namespace HumHum.Backend.Models
{
    public class DatabaseOperationResult
    {
        public bool Result { get; set; }

        public bool IsModified { get; set; }

        public Exception Error { get; set; }

        public object Data { get; set; }
    }
}
