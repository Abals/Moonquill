namespace Moonquill;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // 중복 실행 방지
        using var mutex = new Mutex(true, @"Local\Moonquill.SingleInstance", out bool isNew);
        if (!isNew)
        {
            MessageBox.Show($"{AppInfo.Name}이(가) 이미 실행 중입니다.\n시스템 트레이를 확인하세요.", AppInfo.Name,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        // --settings 로 실행하면 시작하자마자 설정창을 연다
        Application.Run(new TrayContext(openSettings: args.Contains("--settings")));
    }
}
