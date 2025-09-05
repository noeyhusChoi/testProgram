using System;

namespace RemoteTest_winform.HW
{
    internal class MH_125 : clsSerial
    {
        public void cmd(byte data)
        {
            Write(new byte[] { data });
        }

        public void cmd(byte[] data)
        {
            Write(data);
        }

        public int Ready()
        {
            // Step 1: Hopper 상태 요청 프리픽스
            Write(new byte[] { 0x80 });
            var response = Read();

            // Step 2: 응답 유효성 검사
            if (response == null || response.Length == 0)
            {
                Console.WriteLine("Hopper 응답 없음 (Step 1)");
                return -1;
            }
            if (response[0] != 0x02)
            {
                Console.WriteLine($"예상치 못한 응답 수신: {response[0]:X2}");
                return -1;
            }

            return 0;
        }

        /// <summary>
        /// Hopper 장치의 에러 코드를 요청하여 반환합니다.
        /// 정상적으로 응답을 받지 못하면 -1를 반환합니다.
        /// </summary>
        /// <returns> 성공시 에러코드, 실패시 -1</returns>
        public int RequestRemainCoins()
        {
            // Step 1: Hopper 상태 요청 프리픽스
            Write(new byte[] { 0x70 });
            var response = Read();

            // Step 2: 응답 유효성 검사
            if (response == null || response.Length == 0)
            {
                Console.WriteLine("Hopper 응답 없음 (Step 1)");
                return -1;
            }
            Console.WriteLine(BitConverter.ToString(response));
            if (response[0] != 0x12)
            {
                Console.WriteLine($"예상치 못한 응답 수신: {response[0]}");
                return -1;
            }

            // Step 3: 코인 갯수 요청
            Write(new byte[] { 0x71 });
            var remainCoinsResponse = Read();

            if (remainCoinsResponse == null || remainCoinsResponse.Length == 0)
            {
                Console.WriteLine("Hopper 응답 없음 (Step 1)");
                return -1;
            }

            if (remainCoinsResponse.Length != 2)
            {
                Console.WriteLine($"예상치 못한 응답 수신: {response[0]:X2}");
                return -1;
            }

            Console.WriteLine(BitConverter.ToString(remainCoinsResponse));

            // Step 5: 정상 에러코드 반환
            return remainCoinsResponse[0] << 8 | remainCoinsResponse[1];
        }

        /// <summary>
        /// Hopper 장치의 에러 코드를 요청하여 반환합니다.
        /// 정상적으로 응답을 받지 못하면 -1를 반환합니다.
        /// </summary>
        /// <returns> 성공시 에러코드, 실패시 -1</returns>
        public int RequestHopperError()
        {
            // Step 1: Hopper 상태 요청 프리픽스
            Write(new byte[] { 0x70 });
            var response = Read();

            // Step 2: 응답 유효성 검사
            if (response == null || response.Length == 0)
            {
                Console.WriteLine("Hopper 응답 없음 (Step 1)");
                return -1;
            }
            if (response[0] != 0x12)
            {
                Console.WriteLine($"예상치 못한 응답 수신: {response[0]:X2}");
                return -1;
            }

            // Step 3: 에러코드 요청
            Write(new byte[] { 0x72 });
            var errorResponse = Read();

            // Step 4: 에러코드 응답 유효성 확인
            if (errorResponse == null || errorResponse.Length == 0)
            {
                Console.WriteLine("Hopper 에러 응답 없음 (Step 2)");
                return -1;
            }

            // Step 5: 정상 에러코드 반환
            return errorResponse[0];
        }

        /// <summary>
        /// Hopper 장치 리셋을 요청합니다.
        /// 0x73 송신 후 수신 값 확인 필요 (프로토콜상 0x3A, 테스트 시 0x00)
        /// </summary>
        /// <returns> 성공시 에러코드, 실패시 -1</returns>
        public int RequsetHopperReset()
        {
            // Step 1: Hopper 상태 요청 프리픽스
            Write(new byte[] { 0x70 });
            var response = Read();

            // Step 2: 응답 유효성 검사
            if (response == null || response.Length == 0)
            {
                Console.WriteLine("Hopper 응답 없음 (Step 1)");
                return -1;
            }
            if (response[0] != 0x12)
            {
                Console.WriteLine($"1 예상치 못한 응답 수신: {response[0]:X2}");
                return -1;
            }

            Console.WriteLine(BitConverter.ToString(response));

            // Step 3: 시작 신호
            Write(new byte[] { 0x73 });
            var beginningResponse = Read();

            // Step 4: 시작 신호 응답 유효성 확인
            if (beginningResponse == null || beginningResponse.Length == 0)
            {
                Console.WriteLine("Hopper 에러 응답 없음 (Step 2)");
                return -1;
            }
            if (beginningResponse[0] != 0x3A)
            {
                Console.WriteLine($"2 예상치 못한 응답 수신: {beginningResponse[0]:X2}");
                return -1;
            }

            Console.WriteLine(BitConverter.ToString(beginningResponse));

            // Step 5: 컨트롤러 준비 신호
            //Write(new byte[] { 0x73 });
            //var readyResponse = Read();

            //// Step 6: 시작 신호 응답 유효성 확인
            //if (readyResponse == null || readyResponse.Length == 0)
            //{
            //    Console.WriteLine("Hopper 에러 응답 없음 (Step 2)");
            //    return -1;
            //}
            //if (readyResponse[0] != 0x02)
            //{
            //    Console.WriteLine($"3 예상치 못한 응답 수신: {readyResponse[0]:X2}");
            //    return -1;
            //}

            //Console.WriteLine(BitConverter.ToString(readyResponse));

            // Step 5: 정상 에러코드 반환
            return 0;
        }

        public void Transaction()
        {
            // 트랜잭션 시작
            Write(new byte[] { 0x80, 0x40 });
            var response = Read();
            if (response == null || response.Length == 0)
            {
                Console.WriteLine("트랜잭션 응답 없음");
                return;
            }

            if (response[0] == 0x02)
            {
                Console.WriteLine("Accept");
                Write(new byte[] { 0x10 });
                return;
            }

            if (response[0] == 0x0F)
            {
                Console.WriteLine("Reject");
                Write(new byte[] { 0x11 });
                return;
            }


            // 트랜잭션 완료
            //cmd(0x81); // 예시: 트랜잭션 완료 명령
        }
    }
}
