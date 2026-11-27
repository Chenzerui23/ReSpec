using System;
using System.IO;
using System.Text;
using System.Threading;
using Steamworks;

// 维护者工具：更新已发布创意工坊项目的简介 / 标签 / 可见性 / 内容 / 封面。
// 游戏自带的 TaleWorlds.MountAndBlade.SteamWorkshop.exe 在 v1.5.7 上
// 对 GetItem / 纯 UpdateItem 路径会静默退出，所以用 Steamworks.NET 直接调用。
class Program
{
    static bool done;
    static SubmitItemUpdateResult_t result;

    static void OnSubmit(SubmitItemUpdateResult_t r, bool ioFailure)
    {
        result = r;
        done = true;
    }

    static void Usage()
    {
        Console.WriteLine("usage: UpdateItem.exe <itemId> <contentFolder|-> <previewImage|-> <descriptionFile|-> <Public|Private|FriendsOnly|-> [changeNote]");
    }

    static ERemoteStoragePublishedFileVisibility ParseVisibility(string s)
    {
        if (s.Equals("Public", StringComparison.OrdinalIgnoreCase))
            return ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityPublic;
        if (s.Equals("FriendsOnly", StringComparison.OrdinalIgnoreCase))
            return ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityFriendsOnly;
        return ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityPrivate;
    }

    static void Main(string[] args)
    {
        if (args.Length < 5)
        {
            Usage();
            return;
        }

        ulong itemId;
        if (!ulong.TryParse(args[0], out itemId))
        {
            Usage();
            return;
        }

        string contentFolder = args[1] == "-" ? null : args[1];
        string previewFile = args[2] == "-" ? null : args[2];
        string descriptionFile = args[3] == "-" ? null : args[3];
        string visibility = args[4] == "-" ? null : args[4];
        string changeNote = args.Length > 5 ? args[5] : "update";

        if (!SteamAPI.Init())
        {
            Console.WriteLine("INIT_FAIL");
            Environment.Exit(2);
        }

        UGCUpdateHandle_t handle = SteamUGC.StartItemUpdate(
            new AppId_t(261550),
            new PublishedFileId_t(itemId));
        Console.WriteLine("HANDLE=" + handle.m_UGCUpdateHandle);

        if (contentFolder != null)
            Console.WriteLine("SET_CONTENT=" + SteamUGC.SetItemContent(handle, contentFolder));

        if (previewFile != null)
            Console.WriteLine("SET_PREVIEW=" + SteamUGC.SetItemPreview(handle, previewFile));

        if (descriptionFile != null)
        {
            string description = File.ReadAllText(descriptionFile, Encoding.UTF8);
            Console.WriteLine("SET_DESC=" + SteamUGC.SetItemDescription(handle, description) + " len=" + description.Length);
        }

        if (visibility != null)
            Console.WriteLine("SET_VISIBILITY=" + SteamUGC.SetItemVisibility(handle, ParseVisibility(visibility)));

        string[] tags = new string[] { "Utility", "UI", "Singleplayer", "v1.5.7" };
        Console.WriteLine("SET_TAGS=" + SteamUGC.SetItemTags(handle, tags));

        SteamAPICall_t call = SteamUGC.SubmitItemUpdate(handle, changeNote);
        CallResult<SubmitItemUpdateResult_t> submitResult = CallResult<SubmitItemUpdateResult_t>.Create();
        submitResult.Set(call, OnSubmit);

        int waited = 0;
        while (!done && waited < 180000)
        {
            SteamAPI.RunCallbacks();
            Thread.Sleep(50);
            waited += 50;

            if (waited % 5000 == 0)
            {
                ulong doneBytes = 0;
                ulong totalBytes = 0;
                EItemUpdateStatus status = SteamUGC.GetItemUpdateProgress(handle, out doneBytes, out totalBytes);
                Console.WriteLine("STATUS=" + status + " " + doneBytes + "/" + totalBytes);
            }
        }

        Console.WriteLine("DONE=" + done);
        if (done)
        {
            Console.WriteLine("ERESULT=" + result.m_eResult);
            Console.WriteLine("NEED_AGREEMENT=" + result.m_bUserNeedsToAcceptWorkshopLegalAgreement);
            Console.WriteLine("ITEM=" + result.m_nPublishedFileId.m_PublishedFileId);
        }

        SteamAPI.Shutdown();

        if (!done || result.m_eResult != EResult.k_EResultOK)
            Environment.Exit(1);
    }
}
