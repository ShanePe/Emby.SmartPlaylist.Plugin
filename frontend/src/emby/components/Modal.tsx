import * as React from 'react';
import * as ReactDOM from 'react-dom';
import { ToastContainer } from 'react-toastify';
import { Button } from '~/emby/components/Button';
import './Modal.css';

export type ModalProps = {
    title?: string;
    confirmLabel: string;
    confirmDisable?: boolean;
    confirmDropdownItem?: {
        icon?: string;
        label: string;
        onClick(): void;
    };
    onClose(): void;
    onConfirm(): void;
    small?: boolean;
};

export const Modal: React.FC<ModalProps> = props => {
    const confirmDropdownRef = React.useRef<HTMLDetailsElement>(null);
    if (props.small === undefined) props.small = false;
    return ReactDOM.createPortal(
        <>

            <div className="dialogBackdrop dialogBackdropOpened" />
            <div className="dialogContainer">
                <ToastContainer containerId="modalToast" />
                <div
                    className={"focuscontainer dialog " + (props.small ? "dialog-small" : "dialog-fixedSize") + " dialog-medium-tall formDialog opened"}
                    data-lockscroll="true"
                    data-history="true"
                    data-autofocus="true"
                    data-removeonclose="true"
                >
                    <div className="formDialogHeader">
                        <button is="paper-icon-button-light" onClick={_ => props.onClose()}>
                            <i className="md-icon"></i>
                        </button>
                        <h3 className="formDialogHeaderTitle">{props.title}</h3>
                    </div>
                    <div className="formDialogContent scrollY">
                        <div className="dialogContentInner">{props.children}</div>
                        <div className="formDialogFooter">
                            {props.confirmDropdownItem ? (
                                <div className="modal-confirm-split">
                                    <Button
                                        type="submit"
                                        onClick={_ => props.onConfirm()}
                                        disabled={props.confirmDisable}
                                    >
                                        {props.confirmLabel}
                                    </Button>
                                    <details className="modal-confirm-options" ref={confirmDropdownRef}>
                                        <summary
                                            className="raised emby-button button-submit"
                                            aria-label="More save options"
                                            title="More save options"
                                        >
                                            <i className="md-icon" aria-hidden="true">arrow_drop_down</i>
                                        </summary>
                                        <div role="menu">
                                            <button
                                                type="button"
                                                role="menuitem"
                                                className="emby-button"
                                                onClick={() => {
                                                    if (confirmDropdownRef.current)
                                                        confirmDropdownRef.current.open = false;
                                                    props.confirmDropdownItem?.onClick();
                                                }}
                                            >
                                                {props.confirmDropdownItem.icon && (
                                                    <i className="md-icon" aria-hidden="true">
                                                        {props.confirmDropdownItem.icon}
                                                    </i>
                                                )}
                                                <span>{props.confirmDropdownItem.label}</span>
                                            </button>
                                        </div>
                                    </details>
                                </div>
                            ) : (
                                <Button
                                    type="submit"
                                    onClick={_ => props.onConfirm()}
                                    isBlock={true}
                                    class="formDialogFooterItem"
                                    disabled={props.confirmDisable}
                                >
                                    {props.confirmLabel}
                                </Button>
                            )}
                        </div>
                    </div>
                </div>
            </div>
        </>,
        document.body
    );
};
