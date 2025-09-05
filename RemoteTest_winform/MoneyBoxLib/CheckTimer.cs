using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading.Tasks;

namespace MoneyBoxLib
{
    public class CheckTimer
    {
        private float lastTimeForFixedTime;

        private const float FPS_INTERVAL = 0.5f;

        private bool isRunning;

        private long baseTicks;

        private long stopTicks;

        private readonly long ticksPerSecond;

        private float lastTime;

        private float frameTime;

        private float deltaTime;

        private long frameCount;

        private float lastUpdate;

        private float fps;

        private bool fixedMode;

        public float FixedModeFPS = 0.04f;

        public bool FixedModeWait = true;

        public bool FixedMode
        {
            get
            {
                return fixedMode;
            }
            set
            {
                fixedMode = value;
                if (fixedMode)
                {
                    Reset();
                }
            }
        }

        public float DeltaTime => deltaTime;

        public float Time => lastTime;

        public float Fps => fps;

        public bool IsRunning => isRunning;

        public long FrameCount => frameCount;

        [DllImport("kernel32")]
        [SuppressUnmanagedCodeSecurity]
        public static extern bool QueryPerformanceFrequency(ref long PerformanceFrequency);

        [DllImport("kernel32")]
        [SuppressUnmanagedCodeSecurity]
        public static extern bool QueryPerformanceCounter(ref long PerformanceCount);

        [DllImport("winmm.dll")]
        [SuppressUnmanagedCodeSecurity]
        public static extern int timeGetTime();

        public CheckTimer()
        {
            if (!QueryPerformanceFrequency(ref ticksPerSecond))
            {
                ticksPerSecond = 1000L;
            }

            fps = 0f;
            isRunning = false;
        }

        public float At1Second(float value)
        {
            return value * DeltaTime;
        }

        public float AtXSecond(float seconds, float value)
        {
            return value / seconds * DeltaTime;
        }

        public void Reset()
        {
            if (stopTicks != 0L)
            {
                baseTicks = stopTicks;
            }
            else if (!QueryPerformanceCounter(ref baseTicks))
            {
                baseTicks = timeGetTime();
            }

            stopTicks = 0L;
            isRunning = true;
            lastUpdate = 0f;
            frameCount = 0L;
            frameTime = 0f;
            deltaTime = 0f;
            if (fixedMode)
            {
                lastTime = 0f;
                frameTime = 0f;
                deltaTime = FixedModeFPS;
                lastTimeForFixedTime = 0f;
            }
        }

        public void Start()
        {
            if (!QueryPerformanceCounter(ref baseTicks))
            {
                baseTicks = timeGetTime();
            }

            isRunning = true;
            lastUpdate = 0f;
            frameCount = 0L;
            frameTime = 0f;
            deltaTime = 0f;
        }

        public void Stop()
        {
            if (isRunning)
            {
                if (!QueryPerformanceCounter(ref stopTicks))
                {
                    stopTicks = timeGetTime();
                }

                isRunning = false;
            }
        }

        public void Continue()
        {
            if (!isRunning)
            {
                long PerformanceCount = 0L;
                if (!QueryPerformanceCounter(ref PerformanceCount))
                {
                    PerformanceCount = timeGetTime();
                }

                baseTicks += PerformanceCount - stopTicks;
                isRunning = true;
            }
        }

        public void Frame()
        {
            if (fixedMode)
            {
                lastTime += deltaTime;
            }
            else
            {
                lastTime = GetTime();
            }

            deltaTime = lastTime - frameTime;
            frameTime += deltaTime;
            frameCount++;
            if (frameTime - lastUpdate > 0.5f)
            {
                fps = (float)frameCount / (frameTime - lastUpdate);
                frameCount = 0L;
                lastUpdate = frameTime;
            }
        }

        public float GetTime()
        {
            long PerformanceCount = 0L;
            if (isRunning)
            {
                if (!QueryPerformanceCounter(ref PerformanceCount))
                {
                    PerformanceCount = timeGetTime();
                }
            }
            else
            {
                PerformanceCount = stopTicks;
            }

            PerformanceCount -= baseTicks;
            return (float)PerformanceCount / (float)ticksPerSecond;
        }

        public void WaitForFixedTime()
        {
            if (lastTimeForFixedTime == 0f)
            {
                lastTimeForFixedTime = GetTime();
            }

            while (GetTime() - lastTimeForFixedTime < FixedModeFPS)
            {
            }

            lastTimeForFixedTime = GetTime();
        }
    }
}
