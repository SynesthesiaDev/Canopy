// Copyright (c) 2026 SynesthesiaDev <synesthesiadev@proton.me>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using Codon.Codec;

namespace Canopy.Configuration;

public record WallpaperBundle(List<Wallpaper> Wallpapers)
{
    public static readonly Codec<WallpaperBundle> CODEC = StructCodec
        .For<WallpaperBundle>()
        .Field("Wallpapers", Wallpaper.CODEC.List(), c => c.Wallpapers)
        .Build((wallpapers) => new WallpaperBundle(wallpapers));
}
