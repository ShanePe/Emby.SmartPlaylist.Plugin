import * as React from 'react';
import { Input } from '~/common/components/Input';
import { formatDateInputValue, parseDateInputValue } from '~/common/helpers/date';

type DateTimeType = 'date' | 'datetime-local';

type DateInputProps = {
    type: DateTimeType;
    value: Date;
    onChange(value: Date): void;
};

export const DateInput: React.FC<DateInputProps> = props => {
    return (
        <>
            <Input
                value={formatDateInputValue(props.value)}
                type={props.type}
                onBlur={e => props.onChange(parseDateInputValue(e.target.value))}
            />
        </>
    );
};
