const MAX_NAME_LENGTH = 64;

interface NameValidation {
  readonly value: string;
  readonly maxLength: number;
  readonly hint: string;
  readonly error: string;
}

export function validateName(input: string, { allowSpaces = false } = {}): NameValidation {
  const value = input.trim();
  const format = `Start with a letter. Use only A-Z, a-z, 0-9,${allowSpaces ? ' spaces,' : ''} and underscores.`;
  const limit = `Max ${MAX_NAME_LENGTH} characters.`;
  const hint = `${format} ${limit}`;
  let error = '';
  if (!value) {
    error = 'This field is required.';
  } else if (value.length > MAX_NAME_LENGTH) {
    error = limit;
  } else if (!/^[A-Za-z][A-Za-z0-9_ ]*$/.test(value) || (!allowSpaces && value.includes(' '))) {
    error = format;
  }
  return { value, maxLength: MAX_NAME_LENGTH, hint, error };
}
