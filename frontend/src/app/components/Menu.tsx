import * as React from 'react';
import Popup from 'reactjs-popup';
import './Menu.css';
import { PopupPosition } from 'reactjs-popup/dist/types';

export type MenuItem = {
    label: string;
    icon?: string;
    hidden?: boolean;
    onClick(): void;
}

export type MenuItemToggle = {
    label: string,
    onToggle(check: boolean): void;
    value: boolean
}

export type MenuProps = {
    menuItems: MenuItem[]
    open?: boolean;
    position?: PopupPosition;
    inline?: boolean;
    triggerLabel?: string;
} & React.HtmlHTMLAttributes<HTMLDivElement>

export const Menu: React.FC<MenuProps> = props => {
    const pos = props.position ? props.position : "left top";
    const [isHovered, setIsHovered] = React.useState(false);
    const [hasFocus, setHasFocus] = React.useState(false);
    const isExpanded = Boolean(props.open || isHovered || hasFocus);
    const menuItems = props.menuItems.map((m, i) => {
        if (m.hidden) {
            return null;
        }

        const content = (
            <>
                {m.icon && (
                    <i className="md-icon button-icon button-icon-left">{m.icon}</i>
                )}
                <span>{m.label}</span>
            </>
        );

        return props.inline
            ? <button className="menu-item" key={i} type="button" role="menuitem" onClick={() => m.onClick()}>{content}</button>
            : <div className="menu-item" key={i} onClick={() => m.onClick()}>{content}</div>;
    });

    if (props.inline) {
        return (
            <div
                className={`menu-dropdown${isExpanded ? ' is-open' : ''}`}
                title={props.title}
                style={props.style}
                onMouseEnter={() => setIsHovered(true)}
                onMouseLeave={() => setIsHovered(false)}
                onFocusCapture={() => setHasFocus(true)}
                onBlurCapture={event => {
                    if (!event.currentTarget.contains(event.relatedTarget as Node | null)) {
                        setHasFocus(false);
                    }
                }}
            >
                <button
                    className="menu-dropdown-trigger"
                    type="button"
                    aria-haspopup="menu"
                    aria-expanded={isExpanded}
                >
                    <span>{props.triggerLabel || props.title || 'Menu'}</span>
                    <i className="md-icon menu-dropdown-icon" aria-hidden="true">expand_more</i>
                </button>
                <div className={`menu menu-dropdown-content${isExpanded ? ' is-open' : ''}`} role="menu">
                    {menuItems}
                </div>
            </div>
        );
    }

    return (
        <Popup
            trigger={<div className='menu-container' {...props}>
                <i className="md-icon">pending</i>
            </div>}
            position={pos}
            open={props.open}
            on='hover'
            closeOnDocumentClick
            mouseLeaveDelay={300}
            mouseEnterDelay={0}
            contentStyle={{ padding: '0px', border: 'none' }}
            arrow={false}
        >
            <div className='menu'>
                {menuItems}
            </div>
        </Popup>
    )
}