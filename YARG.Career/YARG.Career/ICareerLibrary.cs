using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using YARG.Career.Setlist;
using YARG.Core;

namespace YARG.Career
{
    public interface ICareerLibrary
    {
        Task<IReadOnlyList<ScoredSong>> GetEligibleAsync(Instrument instrument, Difficulty difficulty, IProgress<float> progress, CancellationToken ct);

        ISet<string> AllHashes();
    }
}
