// Copyright (c) 2026 SynesthesiaDev <synesthesiadev@proton.me>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using Canopy.Configuration;

namespace Canopy.Providers;

public class SeasonProvider : IProvider<SeasonType>
{
    public SeasonType Get()
    {
        var now = DateTimeOffset.Now;

        return (now.Month, now.Day) switch
        {
            (>= 12, _) or (<= 2, _) or (3, < 21) => SeasonType.Winter,
            (<= 5, _) or (6, < 21) => SeasonType.Spring,
            (<= 8, _) or (9, < 23) => SeasonType.Summer,
            _ => SeasonType.Autumn
        };
    }

    public void Dispose()
    {
    }
}
