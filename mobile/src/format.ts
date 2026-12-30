// The server sends dates as yyyy-MM-dd and times as HH:mm:ss.
export const time = (value: string) => value.slice(0, 5);

export const day = (value: string) => value.slice(0, 10);

const pad = (value: number) => String(value).padStart(2, "0");

export function nextDays(count: number) {
  return Array.from({ length: count }, (_, offset) => {
    const date = new Date();
    date.setDate(date.getDate() + offset);
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
  });
}
