using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace RemoteTest_winform
{
    public class VoiceTag
    {
        public List<string> TailoredScenarios { get; set; }
        public List<string> VoicePersonalities { get; set; }
    }

    public class Voice
    {
        //public string Name { get; set; }
        public string DisplayName { get; set; }
        //public string LocalName { get; set; }
        public string ShortName { get; set; }
        public string Gender { get; set; }
        public string Locale { get; set; }
        //public string LocaleName { get; set; }
        public string SampleRateHertz { get; set; }
        // public string VoiceType { get; set; }
        //public string Status { get; set; }
        public VoiceTag VoiceTag { get; set; }
        //public string WordsPerMinute { get; set; }
        public List<string> StyleList { get; set; }
        public List<string> SecondaryLocaleList { get; set; }
    }


    public class TtsOptions
    {
        public string VoiceName { get; set; } = "ko-KR-SunHiNeural";
        public string Style { get; set; } = "cheerful";
        public string Rate { get; set; } = "+0%";
        public string Pitch { get; set; } = "+0Hz";
        public string Volume { get; set; } = "default";
        public string EmphasisLevel { get; set; } = "strong"; // none, moderate, strong, reduced
        public string IpaPhoneme { get; set; } = null; // 예: "annyeonghaseyo"
        public string IpaText { get; set; } = null;    // 예: "안녕하세요"
        public int BreakMs { get; set; } = 0;          // 쉼표(일시정지) ms
    }

    internal class AzureTTS
    {
        private List<Voice> voices = new List<Voice>();
        public Dictionary<string, string> localeToKorean = new Dictionary<string, string>
{
    { "af-ZA", "아프리칸스어(남아프리카 공화국)" },
    { "am-ET", "암하라어(에티오피아)" },
    { "ar-AE", "아랍어(아랍에미리트)" },
    { "ar-BH", "아랍어(바레인)" },
    { "ar-DZ", "아랍어(알제리)" },
    { "ar-EG", "아랍어(이집트)" },
    { "ar-IQ", "아랍어(이라크)" },
    { "ar-JO", "아랍어(요르단)" },
    { "ar-KW", "아랍어(쿠웨이트)" },
    { "ar-LB", "아랍어(레바논)" },
    { "ar-LY", "아랍어(리비아)" },
    { "ar-MA", "아랍어(모로코)" },
    { "ar-OM", "아랍어(오만)" },
    { "ar-QA", "아랍어(카타르)" },
    { "ar-SA", "아랍어(사우디아라비아)" },
    { "ar-SY", "아랍어(시리아)" },
    { "ar-TN", "아랍어(튀니지)" },
    { "ar-YE", "아랍어(예멘)" },
    { "as-IN", "아삼어(인도)" },
    { "az-AZ", "아제르바이잔어(아제르바이잔)" },
    { "bg-BG", "불가리아어(불가리아)" },
    { "bn-BD", "벵골어(방글라데시)" },
    { "bn-IN", "벵골어(인도)" },
    { "bs-BA", "보스니아어(보스니아 헤르체고비나)" },
    { "ca-ES", "카탈루냐어(스페인)" },
    { "cs-CZ", "체코어(체코)" },
    { "cy-GB", "웨일스어(영국)" },
    { "da-DK", "덴마크어(덴마크)" },
    { "de-AT", "독일어(오스트리아)" },
    { "de-CH", "독일어(스위스)" },
    { "de-DE", "독일어(독일)" },
    { "el-GR", "그리스어(그리스)" },
    { "en-AU", "영어(호주)" },
    { "en-CA", "영어(캐나다)" },
    { "en-GB", "영어(영국)" },
    { "en-IE", "영어(아일랜드)" },
    { "en-IN", "영어(인도)" },
    { "en-US", "영어(미국)" },
    { "es-ES", "스페인어(스페인)" },
    { "es-MX", "스페인어(멕시코)" },
    { "et-EE", "에스토니아어(에스토니아)" },
    { "eu-ES", "바스크어(스페인)" },
    { "fa-IR", "페르시아어(이란)" },
    { "fi-FI", "핀란드어(핀란드)" },
    { "fil-PH", "필리핀어(필리핀)" },
    { "fr-BE", "프랑스어(벨기에)" },
    { "fr-CA", "프랑스어(캐나다)" },
    { "fr-CH", "프랑스어(스위스)" },
    { "fr-FR", "프랑스어(프랑스)" },
    { "ga-IE", "아일랜드어(아일랜드)" },
    { "gl-ES", "갈리시아어(스페인)" },
    { "he-IL", "히브리어(이스라엘)" },
    { "hi-IN", "힌디어(인도)" },
    { "hr-HR", "크로아티아어(크로아티아)" },
    { "hu-HU", "헝가리어(헝가리)" },
    { "hy-AM", "아르메니아어(아르메니아)" },
    { "id-ID", "인도네시아어(인도네시아)" },
    { "is-IS", "아이슬란드어(아이슬란드)" },
    { "it-IT", "이탈리아어(이탈리아)" },
    { "ja-JP", "일본어(일본)" },
    { "jv-ID", "자바어(인도네시아)" },
    { "ka-GE", "조지아어(조지아)" },
    { "kk-KZ", "카자흐어(카자흐스탄)" },
    { "km-KH", "크메르어(캄보디아)" },
    { "kn-IN", "칸나다어(인도)" },
    { "ko-KR", "한국어(대한민국)" },
    { "lo-LA", "라오어(라오스)" },
    { "lt-LT", "리투아니아어(리투아니아)" },
    { "lv-LV", "라트비아어(라트비아)" },
    { "mk-MK", "마케도니아어(북마케도니아)" },
    { "ml-IN", "말라얄람어(인도)" },
    { "mn-MN", "몽골어(몽골)" },
    { "ms-MY", "말레이어(말레이시아)" },
    { "mt-MT", "몰타어(몰타)" },
    { "my-MM", "버마어(미얀마)" },
    { "nb-NO", "노르웨이어(노르웨이)" },
    { "ne-NP", "네팔어(네팔)" },
    { "nl-BE", "네덜란드어(벨기에)" },
    { "nl-NL", "네덜란드어(네덜란드)" },
    { "pl-PL", "폴란드어(폴란드)" },
    { "ps-AF", "파슈토어(아프가니스탄)" },
    { "pt-BR", "포르투갈어(브라질)" },
    { "pt-PT", "포르투갈어(포르투갈)" },
    { "ro-RO", "루마니아어(루마니아)" },
    { "ru-RU", "러시아어(러시아)" },
    { "si-LK", "싱할라어(스리랑카)" },
    { "sk-SK", "슬로바키아어(슬로바키아)" },
    { "sl-SI", "슬로베니아어(슬로베니아)" },
    { "so-SO", "소말리어(소말리아)" },
    { "sq-AL", "알바니아어(알바니아)" },
    { "sr-RS", "세르비아어(세르비아)" },
    { "su-ID", "순다어(인도네시아)" },
    { "sv-SE", "스웨덴어(스웨덴)" },
    { "sw-KE", "스와힐리어(케냐)" },
    { "ta-IN", "타밀어(인도)" },
    { "te-IN", "텔루구어(인도)" },
    { "th-TH", "태국어(태국)" },
    { "tr-TR", "터키어(터키)" },
    { "uk-UA", "우크라이나어(우크라이나)" },
    { "ur-PK", "우르두어(파키스탄)" },
    { "uz-UZ", "우즈베크어(우즈베키스탄)" },
    { "vi-VN", "베트남어(베트남)" },
    { "zh-CN", "중국어(중국)" },
    { "zh-HK", "중국어(홍콩)" },
    { "zh-TW", "중국어(대만)" },
    { "zu-ZA", "줄루어(남아프리카 공화국)" },
        { "en-HK", "영어(홍콩)" },
    { "en-KE", "영어(케냐)" },
    { "en-NG", "영어(나이지리아)" },
    { "en-NZ", "영어(뉴질랜드)" },
    { "en-PH", "영어(필리핀)" },
    { "en-SG", "영어(싱가포르)" },
    { "en-TZ", "영어(탄자니아)" },
    { "en-ZA", "영어(남아프리카 공화국)" },
    { "es-AR", "스페인어(아르헨티나)" },
    { "es-BO", "스페인어(볼리비아)" },
    { "es-CL", "스페인어(칠레)" },
    { "es-CO", "스페인어(콜롬비아)" },
    { "es-CR", "스페인어(코스타리카)" },
    { "es-CU", "스페인어(쿠바)" },
    { "es-DO", "스페인어(도미니카공화국)" },
    { "es-EC", "스페인어(에콰도르)" },
    { "es-GQ", "스페인어(적도 기니)" },
    { "es-GT", "스페인어(과테말라)" },
    { "es-HN", "스페인어(온두라스)" },
    { "es-NI", "스페인어(니카라과)" },
    { "es-PA", "스페인어(파나마)" },
    { "es-PE", "스페인어(페루)" },
    { "es-PR", "스페인어(푸에르토리코)" },
    { "es-PY", "스페인어(파라과이)" },
    { "es-SV", "스페인어(엘살바도르)" },
    { "es-US", "스페인어(미국)" },
    { "es-UY", "스페인어(우루과이)" },
    { "es-VE", "스페인어(베네수엘라)" },
    { "gu-IN", "구자라트어(인도)" },
    { "iu-Cans-CA", "이누크티투트어(캐나다, 음소문자)" },
    { "iu-Latn-CA", "이누크티투트어(캐나다, 로마자)" },
    { "mr-IN", "마라티어(인도)" },
    { "or-IN", "오리아어(인도)" },
    { "pa-IN", "펀자브어(인도)" },
    { "sr-Latn-RS", "세르비아어(세르비아, 로마자)" },
    { "sw-TZ", "스와힐리어(탄자니아)" },
    { "ta-LK", "타밀어(스리랑카)" },
    { "ta-MY", "타밀어(말레이시아)" },
    { "ta-SG", "타밀어(싱가포르)" },
    { "ur-IN", "우르두어(인도)" },
    { "wuu-CN", "우어(중국, 상하이 방언)" },
    { "yue-CN", "광동어(중국)" },
    { "zh-CN-henan", "중국어(중국, 허난)" },
    { "zh-CN-liaoning", "중국어(중국, 랴오닝)" },
    { "zh-CN-shaanxi", "중국어(중국, 산시)" },
    { "zh-CN-shandong", "중국어(중국, 산둥)" },
    { "zh-CN-sichuan", "중국어(중국, 쓰촨)" }
};

        private readonly string speechKey = "GAWUbUUc2vDEg7pBbdclvsjIRayRFKHFGMDK9WcHZcnnZh8KXiGLJQQJ99BFACNns7RXJ3w3AAAYACOGYZ1S";       // Azure Portal에서 발급받은 키
        private readonly string serviceRegion = "koreacentral";               // 예: "koreacentral", "eastus"
        private SpeechConfig speechConfig;
        private AudioConfig audioConfig;

        private TtsOptions ttsOptions;

        public AzureTTS()
        {
            speechConfig = SpeechConfig.FromSubscription(speechKey, serviceRegion);
            audioConfig = AudioConfig.FromWavFileOutput("output.wav");

            // 옵션 세팅
            ttsOptions = new TtsOptions
            {
                VoiceName = "ko-KR-SunHiNeural",
                Style = "excited",
                Rate = "+10%",
                Pitch = "+5Hz",
                Volume = "+2%",
                EmphasisLevel = "strong",
                IpaPhoneme = "annjʌŋhaːsejo",  // IPA 표기
                IpaText = "안녕하세요",           // 텍스트
                BreakMs = 500
            };
        }

        public async Task Test()
        {
            var text = "Azure TTS 커스텀 예제입니다.";
            var ssml = BuildSsml(text, ttsOptions);

            using (var synthesizer = new SpeechSynthesizer(speechConfig, audioConfig))
            {
                var result = await synthesizer.SpeakSsmlAsync(ssml);

                if (result.Reason == ResultReason.SynthesizingAudioCompleted)
                    Console.WriteLine("음성 파일 저장 완료!");
                else
                {
                    var cancel = SpeechSynthesisCancellationDetails.FromResult(result);
                    Console.WriteLine($"합성 취소: {cancel.Reason} {cancel.ErrorDetails}");
                }
            }
        }

        public async Task Play(string text = null, TtsOptions options = null)
        {
            // 옵션이 없으면 기본값 사용
            var opts = options ?? ttsOptions;
            var speakText = text ?? "언어를 선택하시고 환전을 시작해보세요.";

            var ssml = BuildSsml(speakText, opts);

            // 1. 스피커로 재생 (파일 저장 안함)
            using (var speakerConfig = AudioConfig.FromDefaultSpeakerOutput())
            using (var synthesizer = new SpeechSynthesizer(speechConfig, speakerConfig))
            {
                var result = await synthesizer.SpeakSsmlAsync(ssml);

                if (result.Reason == ResultReason.SynthesizingAudioCompleted)
                    Console.WriteLine("음성 재생 완료!");
                else
                {
                    var cancel = SpeechSynthesisCancellationDetails.FromResult(result);
                    Console.WriteLine($"합성 취소: {cancel.Reason} {cancel.ErrorDetails}");
                }
            }
        }

        public async Task Play(string ssml_)
        {
            var ssml = ssml_;

            // 1. 스피커로 재생 (파일 저장 안함)
            using (var speakerConfig = AudioConfig.FromDefaultSpeakerOutput())
            using (var synthesizer = new SpeechSynthesizer(speechConfig, speakerConfig))
            {
                var result = await synthesizer.SpeakSsmlAsync(ssml);

                if (result.Reason == ResultReason.SynthesizingAudioCompleted)
                    Console.WriteLine("음성 재생 완료!");
                else
                {
                    var cancel = SpeechSynthesisCancellationDetails.FromResult(result);
                    Console.WriteLine($"합성 취소: {cancel.Reason} {cancel.ErrorDetails}");
                }
            }
        }

        public string BuildSsml(string text, TtsOptions opts)
        {
            ttsOptions = new TtsOptions
            {
                VoiceName = "ko-KR-JiMinNeural",
                Style = "excited",
                Rate = "+5%",
                Pitch = "+30Hz",
                Volume = "+100%",
                EmphasisLevel = "reduced",
                IpaPhoneme = "annjʌŋhaːsejo",  // IPA 표기
                IpaText = "안녕하세요",           // 텍스트
                BreakMs = 10000
            };

            //// 강조 처리
            //if (!string.IsNullOrWhiteSpace(opts.EmphasisLevel))
            //    text = $"<emphasis level='{opts.EmphasisLevel}'>{text}</emphasis>";
            ////text = $"<emphasis level='{opts.EmphasisLevel}'>1234</emphasis>";

            // IPA 커스텀 발음 처리
            //if (!string.IsNullOrWhiteSpace(opts.IpaPhoneme) && !string.IsNullOrWhiteSpace(opts.IpaText))
            //    text += $" <phoneme alphabet='ipa' ph='{opts.IpaPhoneme}'>{opts.IpaText}</phoneme>";

            // 일시정지 처리
            //if (opts.BreakMs > 0)
            //    text += $" <break time='{opts.BreakMs}ms'/>";

            // 볼륨은 SSML prosody에서만 지원, default면 미적용
            var volume = opts.Volume != "'10'" ? $" volume='{opts.Volume}'" : "";

            var ssml = $@"
                    <speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis'
                        xmlns:mstts='http://www.w3.org/2001/mstts' xml:lang='ko-KR'>
                        <voice name='{opts.VoiceName}'>
                            <mstts:express-as style='{opts.Style}'>
                                <prosody rate='{opts.Rate}' pitch='{opts.Pitch}' {volume}>
                                    {text}
                                </prosody>
                            </mstts:express-as>
                        </voice>
                    </speak>";

            return ssml;
        }

        public async Task<List<Voice>> GetList()
        {
            string region = "koreacentral";
            string endpoint = $"https://{region}.tts.speech.microsoft.com/cognitiveservices/voices/list";

            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Ocp-Apim-Subscription-Key", speechKey);

                HttpResponseMessage response = await client.GetAsync(endpoint);
                if (response.IsSuccessStatusCode)
                {
                    string result = await response.Content.ReadAsStringAsync();

                    // JSON을 객체로 역직렬화
                    voices = JsonConvert.DeserializeObject<List<Voice>>(result);

                    // 예시 출력
                    foreach (var voice in voices)
                    {
                        Console.WriteLine($"{localeToKorean[voice.Locale],-30} | {voice.DisplayName,-20} | {(voice.Gender == "Male" ? "남성" : "여성") ,-10} | {(voice.StyleList != null ? string.Join(", ", voice.StyleList) : "")}");
                        voice.Locale = localeToKorean.ContainsKey(voice.Locale) ? localeToKorean[voice.Locale] : voice.Locale;
                    }
                    Console.WriteLine(voices.Count);
                    return voices;
                }
                else
                {
                    Console.WriteLine($"요청 실패: {response.StatusCode}");
                    return null;
                }
            }
        }


        public List<Voice> GetVoiceList()
        {
            Console.WriteLine(voices.Count + "RETURN");
            return voices;
        }
    }
}
