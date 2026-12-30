const DATE_TIME_FORMATTER = new Intl.DateTimeFormat('es-ES', {
  dateStyle: 'short',
  timeStyle: 'short',
});

export const formatDateTimeLocal = (isoString: string): string => {
  const date = new Date(isoString);

  if (Number.isNaN(date.getTime())) {
    return isoString;
  }

  return DATE_TIME_FORMATTER.format(date);
};

export const toApiDateTimeOffset = (localInputValue: string): string | undefined => {
  const trimmed = localInputValue.trim();

  if (trimmed.length === 0) {
    return undefined;
  }

  const date = new Date(trimmed);

  if (Number.isNaN(date.getTime())) {
    return undefined;
  }

  return date.toISOString();
};
