using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PipHop
{
    /// <summary>Eight wind poses of the 11 x 17 painting grid per world (Resources/Data/foliage_poses.bytes).</summary>
    public sealed class FoliagePoses
    {
        public const int Frames = 8, Floats = WarpedImage.Count * 2;
        private readonly Dictionary<string, float[][]> worlds = new Dictionary<string, float[][]>();

        public static FoliagePoses Load()
        {
            FoliagePoses poses = new FoliagePoses();
            TextAsset asset = Resources.Load<TextAsset>("Data/foliage_poses");
            if (asset == null)
            {
                Debug.LogWarning("PipHop: foliage_poses.bytes is missing; paintings will not sway");
                return poses;
            }
            using (BinaryReader reader = new BinaryReader(new MemoryStream(asset.bytes)))
            {
                int count = reader.ReadInt32();
                for (int w = 0; w < count; w++)
                {
                    string name = Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadByte()));
                    float[][] frames = new float[Frames][];
                    for (int f = 0; f < Frames; f++)
                    {
                        frames[f] = new float[Floats];
                        for (int i = 0; i < Floats; i++) frames[f][i] = reader.ReadSingle();
                    }
                    poses.worlds[name] = frames;
                }
            }
            return poses;
        }

        public float[][] For(string world)
        {
            float[][] frames;
            return world != null && worlds.TryGetValue(world, out frames) ? frames : null;
        }
    }
}
