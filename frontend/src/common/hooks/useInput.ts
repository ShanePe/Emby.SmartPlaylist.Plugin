import * as React from 'react';

export const useInput = (
    initialValue: string | number | string[],
    onChange?: React.ChangeEventHandler<HTMLInputElement>,
): React.InputHTMLAttributes<HTMLInputElement> => {
    const [value, setValue] = React.useState(initialValue);

    return {
        value: value,
        onChange: event => {
            setValue(event.target.value);
            if (onChange)
                onChange(event);
        },
    };
};
