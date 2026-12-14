#if YandexGamesPlatform_yg
namespace YG.EditorScr.BuildModify
{
    public partial class ModifyBuild
    {
        public static void OwnHost()
        {
            if (YG2.infoYG.platformInfo.ownHost)
            {
                // Используется относительный путь /sdk.js, абсолютный S3 не используется (требование 1.7)
                AddIndexCode("<script src=\"/sdk.js\"></script>", CodeType.Head);
            }
        }
    }
}
#endif