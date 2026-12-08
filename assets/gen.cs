//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
// dotnet add package Svg.Skia
// dotnet add package SkiaSharp
using SkiaSharp;
using Svg.Skia;

using var svg = new SKSvg();
svg.Load("assets/icon.svg");

// تصدير الأيقونة بدقة 256x256 بكسل بصيغة PNG
svg.Save("assets/icon.png", SKColors.Transparent, scaleX: 1.0f, scaleY: 1.0f);
Console.WriteLine("NuGet icon.png generated successfully!");
