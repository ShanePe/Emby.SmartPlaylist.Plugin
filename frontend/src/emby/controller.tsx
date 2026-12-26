import * as React from 'react';
import * as ReactDOM from 'react-dom';
import { App } from '../app/components/App';

export default function SmartPlaylistController(view: HTMLElement): void {
    const appElement = view.querySelector<HTMLElement>('#smartplaylist-root');

    if (!appElement) {
        throw new Error('Smart Playlist app root was not found.');
    }

    ReactDOM.render(<App appId={appElement.getAttribute('data-app-id')} />, appElement);
}
