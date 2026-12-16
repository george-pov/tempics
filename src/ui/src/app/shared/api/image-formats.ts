export const IMAGE_MIME_TYPES = {
  png: 'image/png',
  jpeg: 'image/jpeg',
  webp: 'image/webp',
  bmp: 'image/bmp',
} as const;

export const ASSET_IMAGE_TYPES = Object.values(IMAGE_MIME_TYPES).join(',');

export function isNonEmptyPng(value: unknown): value is Blob {
  return value instanceof Blob && value.type === IMAGE_MIME_TYPES.png && value.size > 0;
}
