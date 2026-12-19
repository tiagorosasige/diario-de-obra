const formato = new Intl.DateTimeFormat('en-CA', {
  timeZone: 'America/Sao_Paulo',
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
});

/** A data de hoje em Brasília, como "yyyy-MM-dd", qualquer que seja o fuso do aparelho. */
export function hojeEmBrasilia(): string {
  return formato.format(new Date());
}
