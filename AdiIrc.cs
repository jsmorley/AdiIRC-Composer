using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

internal static class AdiIrc
{
    private const uint GetText = 0x000D, GetTextLength = 0x000E, SetText = 0x000C;
    private const uint MdiGetActive = 0x0229;
    private const int Style = -16, ReadOnly = 0x0800;
    private const uint KeyDown = 0x0100, KeyUp = 0x0101;
    private const int Enter = 0x0D, EnterScanCode = 0x1C;
    private const uint AbortIfHung = 0x0002, ErrorOnExit = 0x0020;

    internal static string Submit(string draft)
    {
        IntPtr edit = FindActiveEditbox();
        if (edit == IntPtr.Zero)
            return "Open an AdiIRC conversation with an input box.";

        string existing = ReadText(edit);
        if (existing == null)
            return "Couldn’t read AdiIRC’s input. Your draft is still here.";
        if (existing.Length != 0)
            return "AdiIRC’s input already has text. Clear it and try again.";
        IntPtr result;
        if (!TryMessage(edit, SetText, IntPtr.Zero, draft, out result) || result == IntPtr.Zero)
            return "Couldn’t fill AdiIRC’s input. Check it before retrying.";

        if (NormalizeNewlines(ReadText(edit)) != NormalizeNewlines(draft))
        {
            TryMessage(edit, SetText, IntPtr.Zero, "", out result);
            return "AdiIRC couldn’t hold the full draft. It wasn’t submitted.";
        }
        if (FindActiveEditbox() != edit)
            return "AdiIRC switched conversations. Check its input before retrying.";

        int keyData = (EnterScanCode << 16) | 1;
        if (!PostMessage(edit, KeyDown, (IntPtr)Enter, (IntPtr)keyData))
            return "Press Enter in AdiIRC to submit the draft.";
        PostMessage(edit, KeyUp, (IntPtr)Enter, (IntPtr)(keyData | unchecked((int)0xC0000000)));
        return null;
    }

    private static IntPtr FindActiveEditbox()
    {
        var processes = new HashSet<uint>();
        foreach (Process process in Process.GetProcessesByName("AdiIRC"))
        {
            using (process)
                processes.Add((uint)process.Id);
        }

        IntPtr edit = IntPtr.Zero;
        EnumWindows(delegate(IntPtr top, IntPtr unused) {
            uint pid;
            GetWindowThreadProcessId(top, out pid);
            if (!processes.Contains(pid) || !IsWindowVisible(top))
                return true;

            IntPtr mdi = FindWindowEx(top, IntPtr.Zero, null, null);
            while (mdi != IntPtr.Zero && !ClassName(mdi).Contains(".MDICLIENT."))
                mdi = FindWindowEx(top, mdi, null, null);
            if (mdi == IntPtr.Zero)
                return true;

            IntPtr active;
            if (!IsWindowEnabled(top) ||
                !TryMessage(mdi, MdiGetActive, IntPtr.Zero, IntPtr.Zero, out active) ||
                active == IntPtr.Zero)
                return false;

            var inputs = new List<IntPtr>();
            EnumChildWindows(active, delegate(IntPtr child, IntPtr ignored) {
                if (IsWindowVisible(child) && IsWindowEnabled(child) &&
                    ClassName(child).Contains(".RichEdit50W.") &&
                    (GetWindowLong(child, Style) & ReadOnly) == 0)
                    inputs.Add(child);
                return true;
            }, IntPtr.Zero);
            if (inputs.Count == 1)
                edit = inputs[0];
            return false;
        }, IntPtr.Zero);
        return edit;
    }

    private static string ClassName(IntPtr window)
    {
        var name = new StringBuilder(256);
        GetClassName(window, name, name.Capacity);
        return name.ToString();
    }

    private static string ReadText(IntPtr edit)
    {
        IntPtr length;
        if (!TryMessage(edit, GetTextLength, IntPtr.Zero, IntPtr.Zero, out length))
            return null;
        // Rich Edit may expand paragraph breaks to CRLF when returning the text.
        int capacity = checked(length.ToInt32() * 2 + 1);
        var value = new StringBuilder(capacity);
        IntPtr copied;
        return TryMessage(edit, GetText, (IntPtr)capacity, value, out copied)
            ? value.ToString() : null;
    }

    private static string NormalizeNewlines(string text)
    {
        return text == null ? null : text.Replace("\r\n", "\n").Replace('\r', '\n');
    }

    private delegate bool WindowCallback(IntPtr window, IntPtr context);

    private static bool TryMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam, out IntPtr result)
    {
        return SendMessageTimeout(window, message, wParam, lParam, AbortIfHung | ErrorOnExit, 500, out result) != IntPtr.Zero;
    }

    private static bool TryMessage(IntPtr window, uint message, IntPtr wParam, string text, out IntPtr result)
    {
        return SendMessageTimeout(window, message, wParam, text, AbortIfHung | ErrorOnExit, 500, out result) != IntPtr.Zero;
    }

    private static bool TryMessage(IntPtr window, uint message, IntPtr wParam, StringBuilder text, out IntPtr result)
    {
        return SendMessageTimeout(window, message, wParam, text, AbortIfHung | ErrorOnExit, 500, out result) != IntPtr.Zero;
    }

    [DllImport("user32.dll")] private static extern bool EnumWindows(WindowCallback callback, IntPtr context);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr parent, WindowCallback callback, IntPtr context);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wParam, StringBuilder lParam, uint flags, uint timeout, out IntPtr result);
}
