import * as React from 'react';
import { AnnualDateRangeValue } from '~/app/types/rule';
import { Input } from '~/common/components/Input';
import { Label } from '~/common/components/Label';

type AnnualDateRangeProps = {
    value: AnnualDateRangeValue;
    onChange(value: AnnualDateRangeValue): void;
};

export const AnnualDateRange: React.FC<AnnualDateRangeProps> = ({ value, onChange }) => (
    <>
        <Input
            aria-label="From month"
            title="From month"
            type="number"
            min={1}
            max={12}
            value={value.fromMonth}
            onBlur={event => onChange({ ...value, fromMonth: Number(event.target.value) })}
        />
        <Input
            aria-label="From day"
            title="From day"
            type="number"
            min={1}
            max={31}
            value={value.fromDay}
            onBlur={event => onChange({ ...value, fromDay: Number(event.target.value) })}
        />
        <Label>to:</Label>
        <Input
            aria-label="To month"
            title="To month"
            type="number"
            min={1}
            max={12}
            value={value.toMonth}
            onBlur={event => onChange({ ...value, toMonth: Number(event.target.value) })}
        />
        <Input
            aria-label="To day"
            title="To day"
            type="number"
            min={1}
            max={31}
            value={value.toDay}
            onBlur={event => onChange({ ...value, toDay: Number(event.target.value) })}
        />
    </>
);
