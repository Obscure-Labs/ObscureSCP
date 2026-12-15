using AdminToys;
using Exiled.API.Features;
using Exiled.API.Features.Roles;
using Exiled.API.Features.Toys;
using MEC;
using Mirror;
using NVorbis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEngine.Profiling;
using VoiceChat.Codec;
using VoiceChat.Networking;

namespace ObscureLabs.API.Features
{
    internal class SpeakerThing
    {
        public static Dictionary<LabApi.Features.Wrappers.Player, SpeakerToy> Toy = new Dictionary<LabApi.Features.Wrappers.Player, SpeakerToy>();

        public void PlaySound(Vector3 pos, string path)
        {

        }

        public static IEnumerator<float> PlaySound(Player p, string path)
        {
            if(!Toy.ContainsKey(p))
            {
                SpeakerToy speaker = UnityEngine.Object.Instantiate(PrefabHelper.GetPrefab<SpeakerToy>(Exiled.API.Enums.PrefabType.SpeakerToy), p.Transform, true);
                NetworkServer.Spawn(speaker.gameObject);
                speaker.NetworkControllerId = (byte)p.Id;
                speaker.NetworkMinDistance = 2f;
                speaker.NetworkMaxDistance = 10f;
                speaker.transform.position = p.Position;
                Toy.Add(p, speaker);
                Log.Info($"Created Speaker Toy For {p.DisplayNickname}");
            }
            else
            {
                OpusStuff o = OpusStuff.Get(p);
                SpeakerToy t = Toy[p];

                Thread thread = new Thread(() =>
                {
                    OpusEncoder encoder = new(VoiceChat.Codec.Enums.OpusApplicationType.Audio);
                    Log.Error("Creating Vorbis Reader");
                    var vorbisReader = new VorbisReader(path);
                    Log.Error("Read file: Sample Rate = " + vorbisReader.SampleRate);

                    var samples = new float[960];  // Change to 960
                    int samplesRead;
                    var frameBuffer = new List<byte[]>();
                    var stopwatch = System.Diagnostics.Stopwatch.StartNew();

                    while ((samplesRead = vorbisReader.ReadSamples(samples, 0, samples.Length)) > 0)
                    {
                        Log.Error("Running through packet");

                        for (int i = samplesRead; i < samples.Length; i++)
                        {
                            samples[i] = 0f;
                        }

                        byte[] encodedAudio = new byte[512];
                        int encodedLength = encoder.Encode(samples, encodedAudio);
                        Log.Error("Encoded length: " + encodedLength);  // Debug log

                        if (encodedLength > 0 && encodedLength <= 512)
                        {
                            Array.Resize(ref encodedAudio, encodedLength);
                            frameBuffer.Add(encodedAudio);
                        }

                        // Send all buffered frames every 20ms
                        if (stopwatch.ElapsedMilliseconds >= 20)
                        {
                            foreach (var frame in frameBuffer)
                            {
                                AudioMessage audioMsg = new AudioMessage(t.ControllerId, frame, frame.Length);
                                p.ReferenceHub.connectionToClient.Send(audioMsg);
                            }
                            frameBuffer.Clear();
                            stopwatch.Restart();
                        }

                        // Sleep for remaining time in 20ms window
                        int remainingMs = 20 - (int)stopwatch.ElapsedMilliseconds;
                        if (remainingMs > 0)
                        {
                            Thread.Sleep(remainingMs);
                        }
                    }
                });
                thread.Start();
            }
            yield return Timing.WaitForOneFrame;
        }
    }
}
