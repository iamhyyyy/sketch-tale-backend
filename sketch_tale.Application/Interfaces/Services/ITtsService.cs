using sketch_tale.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Services;

public interface ITtsService
{
    Task<byte[]> GenerateAudioAsync(string text, CancellationToken cancellationToken = default);
}


