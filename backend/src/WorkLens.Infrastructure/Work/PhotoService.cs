using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Profile photos, re-encoded so that nothing from the upload survives but the picture (EMP-06).</summary>
public sealed class PhotoService(WorkLensDbContext db) : IPhotoService
{
    private const int Size = 256;
    private const int MinSide = 128;
    private const int MaxSide = 4096;

    public async Task<byte[]?> GetAsync(Guid employeeId, CancellationToken cancellationToken = default) =>
        (await db.Set<EmployeePhoto>().AsNoTracking().FirstOrDefaultAsync(photo => photo.EmployeeId == employeeId, cancellationToken))?.Image;

    public async Task SaveAsync(Guid employeeId, byte[] upload, CancellationToken cancellationToken = default)
    {
        var image = Square(upload);
        var photo = await db.Set<EmployeePhoto>().FirstOrDefaultAsync(entry => entry.EmployeeId == employeeId, cancellationToken);
        if (photo is null)
        {
            db.Set<EmployeePhoto>().Add(new EmployeePhoto { EmployeeId = employeeId, Image = image });
        }
        else
        {
            photo.Image = image;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var photos = await db.Set<EmployeePhoto>().Where(entry => entry.EmployeeId == employeeId).ToListAsync(cancellationToken);
        db.Set<EmployeePhoto>().RemoveRange(photos);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static DomainException Refused(string code) => DomainException.ForField(ErrorCodes.ValidationFailed, "photo", [code]);

    /// <summary>Checks the size before decoding, then crops the middle square and encodes it as WebP.</summary>
    private static byte[] Square(byte[] upload)
    {
        using var data = SKData.CreateCopy(upload);
        using var codec = SKCodec.Create(data) ?? throw Refused("FORMAT");
        var info = codec.Info;
        if (codec.EncodedFormat is not (SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Webp)
            || Math.Min(info.Width, info.Height) < MinSide || Math.Max(info.Width, info.Height) > MaxSide)
        {
            throw Refused("FORMAT");
        }

        using var source = SKBitmap.Decode(codec) ?? throw Refused("FORMAT");
        var side = Math.Min(source.Width, source.Height);
        var left = (source.Width - side) / 2;
        var top = (source.Height - side) / 2;
        using var surface = SKSurface.Create(new SKImageInfo(Size, Size));
        using var original = SKImage.FromBitmap(source);
        surface.Canvas.DrawImage(original, new SKRect(left, top, left + side, top + side), new SKRect(0, 0, Size, Size), new SKSamplingOptions(SKCubicResampler.Mitchell));
        using var result = surface.Snapshot();
        using var encoded = result.Encode(SKEncodedImageFormat.Webp, 85);
        return encoded.ToArray();
    }
}
