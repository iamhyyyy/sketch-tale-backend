using sketch_tale.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface IAzureTtsService
{
    Task<byte[]> GenerateAudioAsync(string text, CancellationToken cancellationToken = default);
}

public interface IVbeeTtsService
{
    Task<byte[]> GenerateAudioAsync(string text, CancellationToken cancellationToken = default);
}
