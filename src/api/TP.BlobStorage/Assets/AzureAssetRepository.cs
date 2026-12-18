using System.Globalization;
using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using TP.Application.Assets;
using TP.Domain.Assets;

namespace TP.BlobStorage.Assets;

public sealed class AzureAssetRepository(BlobContainerClient container) : IAssetRepository
{
    private const string WidthKey = "width";
    private const string HeightKey = "height";

    public async Task CreateAsync(
        Guid userId, AssetKey key, DecodedAsset image, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(image.Width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(image.Height);

        var blobClient = GetAssetBlob(userId, key);
        var options = CreateUploadOptions(image);

        try
        {
            await blobClient.UploadAsync(BinaryData.FromBytes(image.ImageBytes), options, cancellationToken);
        }
        catch (RequestFailedException exception) when (
            exception.ErrorCode is "BlobAlreadyExists" or "ConditionNotMet")
        {
            throw new AssetExistsException();
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new AssetUnavailableException();
        }
    }

    public async Task<bool> DeleteAsync(Guid userId, AssetKey key, CancellationToken cancellationToken)
    {
        var blob = GetAssetBlob(userId, key);
        try
        {
            await blob.DeleteAsync(cancellationToken: cancellationToken);
            return true;
        }
        catch (RequestFailedException exception) when (exception.ErrorCode == BlobErrorCode.BlobNotFound)
        {
            return false;
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new AssetUnavailableException();
        }
    }

    public async Task<AssetContent?> FindAsync(Guid userId, AssetKey key, CancellationToken cancellationToken)
    {
        var blob = GetAssetBlob(userId, key);
        try
        {
            var response = await blob.DownloadStreamingAsync(new BlobDownloadOptions(), cancellationToken);
            using var download = response.Value;
            var length = download.Details.ContentLength;
            if (length is <= 0 or > ImageUploadPolicy.MaxImageBytes)
            {
                throw new InvalidDataException("Invalid asset size.");
            }

            var bytes = new byte[length];
            await download.Content.ReadExactlyAsync(bytes, cancellationToken);
            return new AssetContent(bytes, download.Details.ContentType);
        }
        catch (RequestFailedException exception) when (exception.ErrorCode == BlobErrorCode.BlobNotFound)
        {
            return null;
        }
        catch (Exception exception) when (IsStorageFailure(exception) || exception is IOException)
        {
            throw new AssetUnavailableException();
        }
    }

    public async Task<IReadOnlyList<AssetSummary>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var prefix = GetPrefix(userId);
        var options = new GetBlobsOptions { Prefix = prefix, Traits = BlobTraits.Metadata };
        var assets = new List<AssetSummary>();
        try
        {
            await foreach (var blobItem in container.GetBlobsAsync(options, cancellationToken))
            {
                assets.Add(MapAsset(blobItem, prefix));
            }
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            throw new AssetUnavailableException();
        }

        return assets;
    }

    private static bool IsStorageFailure(Exception exception) =>
        exception is RequestFailedException or AuthenticationFailedException or HttpRequestException;

    private static AssetSummary MapAsset(BlobItem blobItem, string prefix)
    {
        var key = blobItem.Name[prefix.Length..];
        return new AssetSummary(key, ReadDimension(blobItem, WidthKey), ReadDimension(blobItem, HeightKey));
    }

    private static string GetPrefix(Guid userId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        return $"{userId:D}/";
    }

    private BlobClient GetAssetBlob(Guid userId, AssetKey key) =>
        container.GetBlobClient(GetPrefix(userId) + key.Value);

    private static BlobUploadOptions CreateUploadOptions(DecodedAsset image) =>
        new()
        {
            Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
            HttpHeaders = new BlobHttpHeaders { ContentType = image.ContentType },
            Metadata = new Dictionary<string, string>
            {
                [WidthKey] = image.Width.ToString(CultureInfo.InvariantCulture),
                [HeightKey] = image.Height.ToString(CultureInfo.InvariantCulture)
            }
        };

    private static int ReadDimension(BlobItem blobItem, string name)
    {
        if (blobItem.Metadata.TryGetValue(name, out var value) &&
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var dimension) &&
            dimension > 0)
        {
            return dimension;
        }

        throw new InvalidDataException("Invalid asset dimensions.");
    }
}
