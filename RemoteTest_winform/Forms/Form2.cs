using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RemoteTest_winform.Forms
{
    public partial class Form2 : Form
    {
        private List<Voice> voices;
        private AzureTTS service;

        private string selectedLocale;
        private string selectedGender;
        private string selectedName;
        private string selectedScenario;
        private string selectedVoice;
        private string selectedStyle;

        private string _text = "";
        private string _rate = "0%";
        private string _pitch = "default";
        private string _volume = "default";

        // 이전 값 저장 (루프 방지)
        private string lastLocale = null;
        private string lastGender = null;
        private string lastName = null;
        private string lastScenario = null;
        private string lastVoice = null;
        private string lastStyle = null;

        public Form2()
        {
            InitializeComponent();

            dgv_Locale.CurrentCellChanged += dgv_Locale_CurrentCellChanged;
            dgv_Gender.CurrentCellChanged += dgv_Gender_CurrentCellChanged;
            dgv_Name.CurrentCellChanged += dgv_Name_CurrentCellChanged;

            button3.Enabled = false; // 전송 버튼 비활성화
        }

        private async void LoadDataAsync()
        {
            service = new AzureTTS();
            await service.GetList();
            voices = service.GetVoiceList();
        }

        // DataGridView 초기화 공통화
        private void InitDataGridView(DataGridView view, DataTable source, string colName)
        {
            view.DataSource = null;
            view.Columns.Clear();
            view.RowHeadersVisible = false;
            view.AllowUserToAddRows = false;
            view.ReadOnly = true;
            view.AllowUserToDeleteRows = false;
            view.AllowUserToOrderColumns = false;
            view.AllowUserToResizeColumns = false;
            view.AllowUserToResizeRows = false;
            if (source.Columns.Count == 0)
                source.Columns.Add(colName);
            view.DataSource = source;
            view.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // 가장 첫 row 선택 (있을 때)
            if (view.Rows.Count > 0)
            {
                view.ClearSelection();
                view.Rows[0].Selected = true;
                view.CurrentCell = view.Rows[0].Cells[0];
            }
        }

        // 리스트를 DataTable로 변환
        private DataTable ListToTable(IEnumerable<string> list, string colName)
        {
            var dt = new DataTable();
            dt.Columns.Add(colName);
            foreach (var item in list)
                dt.Rows.Add(item);
            return dt;
        }

        // 데이터 계층별 클리어
        private void ClearLowerGrids(int stage)
        {
            if (stage <= 1)
                dgv_Gender.DataSource = null;
            if (stage <= 2)
                dgv_Name.DataSource = null;
            if (stage <= 3)
            {
                dataGridView1.DataSource = null;
                dataGridView2.DataSource = null;
                dataGridView3.DataSource = null;
            }
        }

        // -----------------------
        // 각 단계별 데이터 추출 함수
        // -----------------------

        private List<string> GetLocaleList()
        {
            return voices?
                .Select(v => v.Locale)
                .Where(x => !string.IsNullOrEmpty(x))
                .Distinct()
                .OrderBy(x => x)
                .ToList() ?? new List<string>();
        }

        private List<string> GetGenderList(string locale)
        {
            return voices?
                .Where(v => v.Locale == locale)
                .Select(v => v.Gender)
                .Distinct()
                .OrderBy(x => x)
                .ToList() ?? new List<string>();
        }

        private List<string> GetNameList(string locale, string gender)
        {
            return voices?
                .Where(v => v.Locale == locale && v.Gender == gender)
                .Select(v => v.DisplayName)
                .Distinct()
                .OrderBy(x => x)
                .ToList() ?? new List<string>();
        }

        private List<string> GetScenarioList(string locale, string name)
        {
            return voices?
                .Where(v => v.Locale == locale && v.DisplayName == name)
                .Select(v => v.VoiceTag?.TailoredScenarios)
                .Where(list => list != null)
                .SelectMany(list => list)
                .Distinct()
                .OrderBy(x => x)
                .ToList() ?? new List<string>();
        }

        private List<string> GetVoiceList(string locale, string name)
        {
            return voices?
                .Where(v => v.Locale == locale && v.DisplayName == name)
                .Select(v => v.VoiceTag?.VoicePersonalities)
                .Where(list => list != null)
                .SelectMany(list => list)
                .Distinct()
                .OrderBy(x => x)
                .ToList() ?? new List<string>();
        }

        private List<string> GetStyleList(string locale, string name)
        {
            return voices?
                .Where(v => v.Locale == locale && v.DisplayName == name)
                .Select(v => v.StyleList)
                .Where(list => list != null)
                .SelectMany(list => list)
                .Distinct()
                .OrderBy(x => x)
                .ToList() ?? new List<string>();
        }


        // -------------------------
        // 이벤트 핸들러
        // -------------------------

        // 초기화 및 국가 목록 로딩 및 자동 연쇄 시작
        private async void Form2_Load(object sender, EventArgs e)
        {
            await Task.Run(() => LoadDataAsync());
        }

        private void button2_Click(object sender, EventArgs e)
        {
            tb_Pitch.Value = 0;
            tb_Rate.Value = 0;
            tb_Volume.Value = 0;

            lastLocale = null;
            lastGender = null;
            lastName = null;
            lastScenario = null;
            lastVoice = null;

            selectedLocale = null;
            selectedGender = null;
            selectedName = null;
            selectedScenario = null;
            selectedVoice = null;


            try
            {
                ClearLowerGrids(1);
                var localeList = GetLocaleList();
                InitDataGridView(dgv_Locale, ListToTable(localeList, "국가"), "국가");

                if (dgv_Locale.Rows.Count > 0)
                    dgv_Locale.CurrentCell = dgv_Locale.Rows[0].Cells[0];

                button3.Enabled = true; // 전송 버튼 활성화
            }
            catch
            {

            }
        }

        // 국가 선택 → 성별
        private void dgv_Locale_CurrentCellChanged(object sender, EventArgs e)
        {
            var cell = dgv_Locale.CurrentCell;
            if (cell == null || cell.RowIndex < 0) return;
            string locale = cell.Value?.ToString();
            if (locale == lastLocale) return; // 값이 안 바뀌면 무시
            lastLocale = locale;
            selectedLocale = locale;

            ClearLowerGrids(2);
            var list = GetGenderList(selectedLocale);
            InitDataGridView(dgv_Gender, ListToTable(list, "성별"), "성별");

            if (dgv_Gender.Rows.Count > 0)
                dgv_Gender.CurrentCell = dgv_Gender.Rows[0].Cells[0];

            lastGender = null; // 하위 값 초기화
        }

        // 성별 선택 → 이름
        private void dgv_Gender_CurrentCellChanged(object sender, EventArgs e)
        {
            var cell = dgv_Gender.CurrentCell;
            if (cell == null || cell.RowIndex < 0) return;
            string gender = cell.Value?.ToString();
            if (gender == lastGender) return;
            lastGender = gender;
            selectedGender = gender;

            ClearLowerGrids(3);
            var list = GetNameList(selectedLocale, selectedGender);
            InitDataGridView(dgv_Name, ListToTable(list, "이름"), "이름");

            if (dgv_Name.Rows.Count > 0)
                dgv_Name.CurrentCell = dgv_Name.Rows[0].Cells[0];

            lastName = null;
        }

        // 이름 선택 → 상황/목소리
        private void dgv_Name_CurrentCellChanged(object sender, EventArgs e)
        {
            var cell = dgv_Name.CurrentCell;
            if (cell == null || cell.RowIndex < 0) return;
            string name = cell.Value?.ToString();
            if (name == lastName) return;
            lastName = name;
            selectedName = name;

            var scenarioList = GetScenarioList(selectedLocale, selectedName);
            var voiceList = GetVoiceList(selectedLocale, selectedName);
            var styleList = GetStyleList(selectedLocale, selectedName);

            // 맨 앞에 "Normal" 옵션 추가 예시
            scenarioList.Insert(0, "Normal");
            voiceList.Insert(0, "Normal");

            InitDataGridView(dataGridView1, ListToTable(scenarioList, "상황"), "상황");
            InitDataGridView(dataGridView2, ListToTable(voiceList, "목소리"), "목소리");
            InitDataGridView(dataGridView3, ListToTable(styleList, "스타일"), "스타일");
        }

        private void dataGridView1_CurrentCellChanged(object sender, EventArgs e)
        {
            var cell = dataGridView1.CurrentCell;
            if (cell == null || cell.RowIndex < 0) return;
            string scenario = cell.Value?.ToString();
            if (scenario == lastScenario) return;
            lastScenario = scenario;
            selectedScenario = scenario;
        }

        private void dataGridView2_CurrentCellChanged(object sender, EventArgs e)
        {
            var cell = dataGridView2.CurrentCell;
            if (cell == null || cell.RowIndex < 0) return;
            string voice = cell.Value?.ToString();
            if (voice == lastVoice) return;
            lastVoice = voice;
            selectedVoice = voice;
        }
        private void dataGridView3_CurrentCellChanged(object sender, EventArgs e)
        {
            var cell = dataGridView3.CurrentCell;
            if (cell == null || cell.RowIndex < 0) return;
            string style = cell.Value?.ToString();
            if (style == lastVoice) return;
            lastStyle = style;
            selectedStyle = style;
        }

        private async void button3_Click(object sender, EventArgs e)
        {
            Console.WriteLine($"{selectedLocale},{selectedGender}, {selectedName}, {selectedScenario}, {selectedVoice}");

            await service.Play(GenerateSsmlWithOptionalVoiceTag());
        }

        public string GenerateSsmlWithOptionalVoiceTag()
        {

            var x1 = voices?.Where(v => v.DisplayName == selectedName).Select(v => v.ShortName).ToList();
            var x2 = voices?.Where(v => v.Locale == selectedLocale).Select(v => v.ShortName).ToList();

            string locale = service.localeToKorean.FirstOrDefault(x => x.Value == selectedLocale).Key;
            string voiceName = voices?.Where((v => v.Locale == selectedLocale && v.DisplayName == selectedName)).Select(v => v.ShortName).FirstOrDefault();
            string rate = _rate;
            string pitch = _pitch;
            string volume = _volume;
            string content = _text;
            string tailoredScenario = selectedScenario;
            string voicePersonality = selectedVoice;

            Console.WriteLine($"{locale} / {voiceName}");

            // VoiceTag 구성 (조건부)
            string voiceTag = "";
            //if (!string.IsNullOrWhiteSpace(tailoredScenario) || !string.IsNullOrWhiteSpace(voicePersonality))
            //{
            //    voiceTag = "<VoiceTag>\n";
            //    if (!string.IsNullOrWhiteSpace(tailoredScenario) || tailoredScenario != "Normal")
            //        voiceTag += $"  <TailoredScenarios>{tailoredScenario}</TailoredScenarios>\n";
            //    if (!string.IsNullOrWhiteSpace(voicePersonality) || voicePersonality != "Normal")
            //        voiceTag += $"  <VoicePersonalities>{voicePersonality}</VoicePersonalities>\n";
            //    voiceTag += "</VoiceTag>\n";
            //}

            // 최종 SSML 생성
            return $@"<speak version=""1.0"" xmlns=""http://www.w3.org/2001/10/synthesis"" xml:lang=""{locale}"">
                        <voice name=""{voiceName}"">
                            {voiceTag}<prosody rate=""{rate}"" pitch=""{pitch}"" volume=""{volume}"">
                              {System.Security.SecurityElement.Escape(content)}
                            </prosody>
                        </voice>
                      </speak>".Trim();
        }

        private void tb_Rate_Scroll(object sender, EventArgs e)
        {
            if (tb_Rate.Value == 0)
            {
                _rate = "0%";
            }
            else if (tb_Rate.Value < 0)
            {
                _rate = $"{tb_Rate.Value}%";
            }
            else
            {
                _rate = $"+{tb_Rate.Value}%";
            }

            label1.Text = _rate;
        }

        private void tb_Pitch_Scroll(object sender, EventArgs e)
        {
            if (tb_Pitch.Value == 0)
            {
                _pitch = "default";
            }
            else if (tb_Pitch.Value < 0)
            {
                _pitch = $"{tb_Pitch.Value}st";
            }
            else
            {
                _pitch = $"+{tb_Pitch.Value}st";
            }

            label2.Text = _pitch;
        }

        private void tb_Volume_Scroll(object sender, EventArgs e)
        {
            if (tb_Volume.Value == 0)
            {
                _volume = "default";
            }
            else if (tb_Volume.Value < 0)
            {
                _volume = $"{tb_Volume.Value}%";
            }
            else
            {
                _volume = $"+{tb_Volume.Value}%";
            }

            label3.Text = _volume;
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            _text = textBox1.Text;
        }

    }
}
