namespace Moonquill;

internal static class AppInfo
{
    /// <summary>화면에 표시되는 프로그램 이름.</summary>
    public const string Name = "Moonquill";

    /// <summary>설정창 머리말에 쓰는 한 줄 소개.</summary>
    public const string Tagline = "단축키 한 번으로 자주 쓰는 문구를 대신 써 드려요";

    /// <summary>Moonquill.csproj 의 &lt;Version&gt; 값 (예: "1.0.0"). exe에 기록된 버전을 읽는다.</summary>
    public static string Version { get; } =
        typeof(AppInfo).Assembly.GetName().Version?.ToString(3) ?? "?";
}
