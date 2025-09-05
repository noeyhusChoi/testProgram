using FMOD;
using System;
using System.Collections.Generic;
using System.Windows.Forms;
using static OpenCvSharp.Stitcher;

namespace MoneyBoxLib
{
    public class SoundControl
    {
        public delegate void EndMusicEventHandler(object sender, EventArgs e);

        public static FMOD.System m_System = null;

        private static Sound m_Sound = null;

        private static Channel m_Channel = null;

        private static string currentMusicPath;

        private static int m_LoopCount = 0;

        private static Timer Loop = null;

        private static CHANNEL_CALLBACK channelCallback;

        public static Dictionary<string, SoundEngine> SoundCtrl = new Dictionary<string, SoundEngine>();

        public static int LoopCount
        {
            get
            {
                return m_LoopCount;
            }
            set
            {
                try
                {
                    if (m_Sound != null)
                    {
                        m_LoopCount = value;
                        m_Sound.setLoopCount(m_LoopCount);
                        m_Channel?.setLoopCount(value);
                    }
                }
                catch
                {
                }
            }
        }

        public static event EndMusicEventHandler EndMusic;

        public unsafe static void Init()
        {
            uint version = 0u;
            Console.WriteLine(Factory.System_Create(ref m_System));
            ErrorCheck(Factory.System_Create(ref m_System));


            ErrorCheck(m_System.getVersion(ref version));
            if (version < 264200)
            {
                throw new ApplicationException("Error! You are using an old version of FMOD " + version.ToString("X") + ". This program requires " + 264200.ToString("X") + ".");
            }

            ErrorCheck(m_System.init(32, INITFLAGS.NORMAL, (IntPtr)(void*)null));
            channelCallback = OnEndMusic;
            Loop = new Timer();
            Loop.Tick += Proc;
            Loop.Interval = 50;
            Loop.Start();
        }

        public static void Deinit()
        {
            try
            {
                SoundCtrl.Clear();
                if (m_Sound != null)
                {
                    ErrorCheck(m_Sound.release());
                }

                if (m_System != null)
                {
                    ErrorCheck(m_System.close());
                    ErrorCheck(m_System.release());
                }

                if (Loop != null)
                {
                    Loop.Stop();
                    Loop = null;
                }
            }
            catch
            {
            }
        }

        public static void Update()
        {
            if (m_System != null)
            {
                ErrorCheck(m_System.update());
            }
        }

        public static void Play(string filename)
        {
            bool isplaying = false;
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.isPlaying(ref isplaying));
            }
            else
            {
                isplaying = false;
            }

            if (currentMusicPath == filename && isplaying)
            {
                return;
            }

            if (currentMusicPath == filename)
            {
                ErrorCheck(m_System.playSound(CHANNELINDEX.FREE, m_Sound, paused: false, ref m_Channel));
            }
            else
            {
                if (m_Sound != null)
                {
                    Stop();
                    ErrorCheck(m_Sound.release());
                }

                ErrorCheck(m_System.createSound(filename, MODE.DEFAULT, ref m_Sound));
                ErrorCheck(m_System.playSound(CHANNELINDEX.FREE, m_Sound, paused: false, ref m_Channel));
                m_Channel.setLoopCount(0);
                currentMusicPath = filename;
            }

            m_Channel?.setCallback(CHANNEL_CALLBACKTYPE.END, channelCallback);
        }

        public static void Play(string filename, int loop)
        {
            bool isplaying = false;
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.isPlaying(ref isplaying));
            }
            else
            {
                isplaying = false;
            }

            if (currentMusicPath == filename && isplaying)
            {
                return;
            }

            if (currentMusicPath == filename)
            {
                ErrorCheck(m_System.playSound(CHANNELINDEX.FREE, m_Sound, paused: false, ref m_Channel));
            }
            else
            {
                if (m_Sound != null)
                {
                    Stop();
                    ErrorCheck(m_Sound.release());
                }

                ErrorCheck(m_System.createSound(filename, MODE.DEFAULT, ref m_Sound));
                LoopCount = loop;
                ErrorCheck(m_System.playSound(CHANNELINDEX.FREE, m_Sound, paused: false, ref m_Channel));
                m_Channel.setLoopCount(m_LoopCount);
                currentMusicPath = filename;
            }

            m_Channel?.setCallback(CHANNEL_CALLBACKTYPE.END, channelCallback);
        }

        public static void Stop()
        {
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.stop());
                m_Channel = null;
            }
        }

        public static bool GetPaused()
        {
            bool paused = false;
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.getPaused(ref paused));
            }

            return paused;
        }

        public static void SetPaused(bool stat)
        {
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.setPaused(stat));
            }
        }

        public static void SetPaused()
        {
            bool paused = false;
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.getPaused(ref paused));
                ErrorCheck(m_Channel.setPaused(!paused));
            }
        }

        public static void SetMute()
        {
            bool mute = false;
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.getMute(ref mute));
                ErrorCheck(m_Channel.setMute(!mute));
            }
        }

        public static void SetMute(bool value)
        {
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.setMute(value));
            }
        }

        public static bool GetMute()
        {
            bool mute = false;
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.getMute(ref mute));
            }

            return mute;
        }

        public static float GetVolume()
        {
            float volume = 1f;
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.getVolume(ref volume));
            }

            return volume;
        }

        public static void SetVolume(float Value)
        {
            Value = Math.Abs(Value);
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.setVolume(Value));
            }
        }

        public static float GetFrequency()
        {
            float frequency = 0f;
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.getFrequency(ref frequency));
            }

            return frequency * 100f / 48000f;
        }

        public static void SetFrequency(float freq)
        {
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.setFrequency(freq * 48000f / 100f));
            }
        }

        public static void SetPosition(uint pos)
        {
            uint length = 0u;
            m_Sound?.getLength(ref length, TIMEUNIT.MS);
            pos = length * pos / 100u;
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.setPosition(pos, TIMEUNIT.MS));
            }
        }

        public static uint GetPosition()
        {
            uint length = 0u;
            if (m_Sound != null)
            {
                ErrorCheck(m_Sound.getLength(ref length, TIMEUNIT.MS));
                uint msPosition = GetMsPosition();
                return 100 * msPosition / length;
            }

            return 0u;
        }

        public static void SetMsPosition(uint ms)
        {
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.setPosition(ms, TIMEUNIT.MS));
            }
        }

        public static uint GetMsPosition()
        {
            uint position = 0u;
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.getPosition(ref position, TIMEUNIT.MS));
            }

            return position;
        }

        public static uint GetLength()
        {
            uint length = 0u;
            m_Sound?.getLength(ref length, TIMEUNIT.MS);
            return length;
        }

        public static void SoundON(bool onoff)
        {
            try
            {
                ChannelGroup channelgroup = null;
                m_System.getMasterChannelGroup(ref channelgroup);
                if (onoff)
                {
                    channelgroup.setVolume(1f);
                }
                else
                {
                    channelgroup.setVolume(0f);
                }
            }
            catch
            {
            }
        }

        public static void SoundStop()
        {
            try
            {
                foreach (KeyValuePair<string, SoundEngine> item in SoundCtrl)
                {
                    item.Value.Stop();
                }
            }
            catch
            {
            }
        }

        public static bool IsPlaying()
        {
            bool isplaying = false;
            if (m_Channel != null)
            {
                ErrorCheck(m_Channel.isPlaying(ref isplaying));
            }

            return isplaying;
        }

        private static void ErrorCheck(RESULT result)
        {
        }

        private static void Proc(object sender, EventArgs e)
        {
            Update();
        }

        private static RESULT OnEndMusic(IntPtr channelraw, CHANNEL_CALLBACKTYPE type, IntPtr commanddata1, IntPtr commanddata2)
        {
            m_Channel = null;
            SoundControl.EndMusic?.Invoke(currentMusicPath, new EventArgs());
            return RESULT.OK;
        }
    }
}
