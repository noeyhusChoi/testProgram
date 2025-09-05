using FMOD;
using System;
using System.IO;

namespace MoneyBoxLib
{
    public class SoundEngine
    {
        private Sound m_Sound;

        private Channel m_Channel;

        private int m_LoopCount;

        private bool m_Mute;

        private bool soundon = true;

        private float m_Volume = 1f;

        private float m_Pan;

        public int SoundLenth;

        public int LoopCount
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

        public int Length
        {
            get
            {
                uint length = 0u;
                ErrorCheck(m_Sound.getLength(ref length, TIMEUNIT.MS), "FMOD failed to get the length of the sound");
                return (int)length;
            }
        }

        public int Position
        {
            get
            {
                if (m_Channel == null)
                {
                    return 0;
                }

                uint position = 0u;
                ErrorCheck(m_Channel.getPosition(ref position, TIMEUNIT.MS), "FMOD failed to get position of the channel");
                return (int)position;
            }
            set
            {
                if (m_Channel != null)
                {
                    ErrorCheck(m_Channel.setPosition((uint)value, TIMEUNIT.MS), "FMOD failed to set the position of the track");
                }
            }
        }

        public float Volume
        {
            get
            {
                if (m_Channel == null)
                {
                    return m_Volume;
                }

                float volume = 1f;
                ErrorCheck(m_Channel.getVolume(ref volume), "FMOD failed to get the volume of the channel");
                return volume;
            }
            set
            {
                m_Volume = value;
                m_Channel?.setVolume(m_Volume);
            }
        }

        public bool IsPlaying
        {
            get
            {
                bool isplaying = false;
                m_Channel?.isPlaying(ref isplaying);
                return isplaying;
            }
            set
            {
                if (value)
                {
                    if (!IsPlaying)
                    {
                        Play();
                    }
                }
                else if (IsPlaying)
                {
                    Stop();
                }
            }
        }

        public float Pan
        {
            get
            {
                if (m_Channel == null)
                {
                    return m_Pan;
                }

                float pan = 0f;
                ErrorCheck(m_Channel.getPan(ref pan), "FMOD failed to get the panning of the channel");
                return pan;
            }
            set
            {
                m_Pan = value;
                m_Channel?.setPan(m_Pan);
            }
        }

        public bool Mute
        {
            get
            {
                if (m_Channel == null)
                {
                    return m_Mute;
                }

                bool mute = false;
                ErrorCheck(m_Channel.getMute(ref mute), "FMOD failed to get the mute status of the channel");
                return mute;
            }
            set
            {
                m_Mute = value;
                m_Channel?.setMute(m_Mute);
            }
        }

        public bool Pause
        {
            get
            {
                if (m_Channel == null)
                {
                    return false;
                }

                bool paused = false;
                ErrorCheck(m_Channel.getPaused(ref paused), "FMOD failed to get pause state");
                return paused;
            }
            set
            {
                if (m_Channel != null)
                {
                    ErrorCheck(m_Channel.setPaused(value), "FMOD failed to change pause state");
                }
            }
        }

        public bool SoundOn
        {
            get
            {
                return soundon;
            }
            set
            {
                try
                {
                    ChannelGroup channelgroup = null;
                    SoundControl.m_System.getMasterChannelGroup(ref channelgroup);
                    if (value)
                    {
                        channelgroup.setVolume(1f);
                    }
                    else
                    {
                        channelgroup.setVolume(0f);
                    }

                    soundon = value;
                }
                catch
                {
                }
            }
        }

        public SoundEngine()
        {
        }

        public SoundEngine(string filename)
        {
            Load(filename);
        }

        ~SoundEngine()
        {
        }

        public void Load(string filename)
        {
            if (!SoundControl.SoundCtrl.ContainsKey(Path.GetFileNameWithoutExtension(filename)))
            {
                ErrorCheck(SoundControl.m_System.createSound(filename, MODE.DEFAULT, ref m_Sound));
            }
        }

        public void Play()
        {
            try
            {
                if (SoundControl.m_System.playSound(CHANNELINDEX.FREE, m_Sound, paused: false, ref m_Channel) == RESULT.OK && m_Channel.setVolume(m_Volume) == RESULT.OK && (m_Pan == 0f || m_Channel.setPan(m_Pan) == RESULT.OK) && (!m_Mute || m_Channel.setMute(m_Mute) == RESULT.OK) && m_Channel.setLoopCount(m_LoopCount) == RESULT.OK)
                {
                    SoundLenth = Length - 1100;
                }
            }
            catch
            {
            }
        }

        public void Play(int loopCount)
        {
            LoopCount = loopCount;
            Play();
        }

        public void Stop()
        {
            m_Channel?.stop();
        }

        public void SoundKey()
        {
            SoundOn = !SoundOn;
        }

        private void ErrorCheck(RESULT result, string messageOnFailure)
        {
            if (result != 0)
            {
                throw new Exception(messageOnFailure + ": " + Error.String(result));
            }
        }

        private void ErrorCheck(RESULT result)
        {
            if (result != 0)
            {
                throw new ApplicationException("FMOD error! " + result.ToString() + " - " + Error.String(result));
            }
        }
    }
}
