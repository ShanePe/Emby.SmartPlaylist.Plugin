export function isValidDate(d: any) {
    return d instanceof Date && !isNaN(d as any);
}

export const parseOrDefault = (value: any) => {
    const date = parseDate(value);
    return isValidDate(date) ? date : new Date();
};

export const parseDate = (value: any): Date => {
    if (isValidDate(value)) {
        return new Date(value);
    }

    return parseIsoDate(value);
};

export const formatDateInputValue = (date: Date): string | undefined => {
    if (!isValidDate(date)) {
        return undefined;
    }

    const pad = (value: number) => value.toString().padStart(2, '0');
    return `${date.getUTCFullYear()}-${pad(date.getUTCMonth() + 1)}-${pad(date.getUTCDate())}`;
};

export const parseDateInputValue = (value: string): Date => {
    const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
    if (!match) {
        return new Date(value);
    }

    const [, year, month, day] = match;
    return new Date(Date.UTC(Number(year), Number(month) - 1, Number(day)));
};

export function parseIsoDate(value) {
    const reISO = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2}):(\d{2}(?:\.\d*))(?:Z|(\+|-)([\d|:]*))?$/;
    if (typeof value === 'string') {
        const a = reISO.exec(value);
        if (a) {
            return new Date(value);
        }
    }
    return value;
}

export function tryParseDate(d: any) {
    var date = Date.parse(d);
    if (isNaN(date))
        throw Error(d + ' is not a valid date.')

    return new Date(date);
}