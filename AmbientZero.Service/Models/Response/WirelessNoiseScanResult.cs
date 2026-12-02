using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AmbientZero.Service.Models.Response
{
    public class WirelessNoiseScanResult
    {
        public int ActiveUplinkChannel {  get; set; }
        public int CurrentAccessPointChannel { get; set; }
        public int RecommendedChannel { get; set; }
        public ChannelNoise[] Channels { get; set; } 

    }

    public class ChannelNoise
    { 
        public int Channel { get; set; }
        public int RawNoise { get; set; }
    }
}
