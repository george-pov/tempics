export const IMAGE_MIME_TYPES = {
  png: 'image/png',
} as const;

export function isNonEmptyPng(value: unknown): value is Blob {
  return value instanceof Blob && value.type === IMAGE_MIME_TYPES.png && value.size > 0;
}
