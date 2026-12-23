// Copyright (c) 2026 Carsten Friedrich
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Reflection;

[assembly: AssemblyTitle("xsnow for Windows")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace WindoX11Toys.XSnow
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            var opt = new Options();
            return ToyApp.Launch("xsnow", args, opt, () => new Snowstorm(opt));
        }
    }
}
