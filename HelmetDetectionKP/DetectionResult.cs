using System;
using System.Collections.Generic;
using System.Text;

namespace HelmetDetectionKP
{
    public class    DetectionResult
    {
        public int ClassId { get; set; }
        public string ClassName { get; set; } = "";
        public float Confidence { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Width { get; set; }
        public float Height
        {
            get; set;
        }
    }
}
