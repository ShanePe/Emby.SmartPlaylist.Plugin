
import { PlaylistEditor } from '~/app/components/PlaylistEditor';
import { SortJobEditor } from '~/app/components/SortJobEditor';
import * as React from 'react';
import { createPlaylistContextValue, PlaylistContext } from '~/app/state/playlist/playlist.context';
import { appReducer, initAppState } from '~/app/state/app.reducer';
import { AppContext, createAppContextValue } from '~/app/state/app.context';
import { loadAppData } from '~/app/app.data';
import { AppData, SavedStarterTemplate } from '~/app/types/appData';
import { PlaylistList } from '~/app/components/PlaylistList';
import { PlaylistDetail } from '~/app/components/PlaylistDetail';
import { version } from '~/emby/app.data';
import './App.css';
import { Confirmation } from '~/emby/components/Confirmation';
import { Modal } from '~/emby/components/Modal';
import BeatLoader from "react-spinners/BeatLoader"
import { dismissToast, openUrl, showError, showInfo, utils_configure } from '~/common/helpers/utils';
import { Export } from './Export';
import { Inline } from '~/common/components/Inline';
import { Import } from './Import';
import { ToastContainer } from 'react-toastify';
import { Playlist } from '~/app/types/playlist';
import { Input } from '~/common/components/Input';
import { DistributePlaylistModal } from '~/app/components/DistributePlaylistModal';
import { StarterTemplatesModal } from '~/app/components/StarterTemplatesModal';
import { getAppPlaylistForPlaylist } from '~/app/state/app.selectors';
import { deleteUserStarterTemplate, saveUserStarterTemplate } from '~/emby/app.data';

export type AppProps = {
    appId: string;
};

enum UIFlags {
    None,
    Export,
    Import,
    Templates
}

utils_configure();

export const App: React.FC<AppProps> = props => {

    const [appState, appDispatcher] = React.useReducer(appReducer, {
        ...initAppState,
    });

    const appContext = createAppContextValue(appState, appDispatcher);

    React.useEffect(() => {
        loadPlaylists();
    }, [props.appId]);

    const {
        addNewPlaylist,
        discardPlaylist,
        savePlaylist,
        saveSortJob,
        getEditedPlaylist,
        isNewPlaylist,
        getViewPlaylist,
        getConfirmation,
        isLoaded,
        getSortJobPlaylist,
        reset
    } = appContext;

    function loadPlaylists() {
        loadAppData(props.appId).then((appData: AppData) => {
            try {
                setStarterTemplates(appData.starterTemplates || []);
                appContext.loadAppData(appData);
            } catch (e) {
                showError({ label: "Error loading playlists", content: e, modal: false });
            }
        });
    }

    const editedPlaylist = getEditedPlaylist();
    const viewPlaylistInfo = getViewPlaylist();
    const confirmation = getConfirmation();
    const loaded = isLoaded()
    const sortJobPlaylist = getSortJobPlaylist();

    const [uiFlag, setUIFlag] = React.useState(UIFlags.None);
    const [actionsMenuOpen, setActionsMenuOpen] = React.useState(false);
    const [distributePlaylist, setDistributePlaylist] = React.useState<Playlist | null>(null);
    const [starterTemplates, setStarterTemplates] = React.useState<SavedStarterTemplate[]>([]);
    const [saveTemplateOpen, setSaveTemplateOpen] = React.useState(false);
    const [templateName, setTemplateName] = React.useState('');
    const [templateDescription, setTemplateDescription] = React.useState('');
    const [savingTemplate, setSavingTemplate] = React.useState(false);

    const doUIFlagResponse = (func, error: string) => {
        try {
            func();
        } catch (e) {
            showError({ label: error, content: e, modal: false });
        } finally {
            setUIFlag(UIFlags.None)
        }
    }

    return (
        <>
            <img
                className="app-brand-watermark"
                src={`../smartplaylist/watermark.png?v=${version}`}
                alt=""
                aria-hidden="true"
                style={{
                    position: 'fixed',
                    inset: 0,
                    width: '100%',
                    height: '100%',
                    objectFit: 'cover',
                    opacity: 0.15,
                    zIndex: 0,
                    pointerEvents: 'none',
                    userSelect: 'none',
                }}
            />
            <div className="app-content" style={{ position: 'relative', zIndex: 1 }}>
                <AppContext.Provider value={appContext}>
                    {loaded && (
                        <div className="playlist-action-row" role="toolbar" aria-label="Playlist actions">
                            <div
                                className={`playlist-action-menu${actionsMenuOpen ? ' is-open' : ''}`}
                                onPointerEnter={event => {
                                    if (event.pointerType === 'mouse') {
                                        setActionsMenuOpen(true);
                                    }
                                }}
                                onPointerLeave={event => {
                                    if (event.pointerType === 'mouse') {
                                        setActionsMenuOpen(false);
                                    }
                                }}
                                onFocus={() => setActionsMenuOpen(true)}
                                onBlur={event => {
                                    if (!event.currentTarget.contains(event.relatedTarget as Node | null)) {
                                        setActionsMenuOpen(false);
                                    }
                                }}
                            >
                                <div
                                    id="playlist-action-buttons"
                                    className="playlist-action-buttons"
                                    aria-hidden={!actionsMenuOpen}
                                >
                                    <button
                                        type="button"
                                        className="app-menu-action app-menu-action-primary"
                                        title="Add Smart Playlist"
                                        aria-label="Add Smart Playlist"
                                        onClick={() => {
                                            setActionsMenuOpen(false);
                                            addNewPlaylist();
                                        }}
                                    >
                                        <i className="md-icon button-icon button-icon-left" aria-hidden="true">add</i>
                                    </button>
                                    <button
                                        type="button"
                                        className="app-menu-action app-menu-action-secondary"
                                        title="Export Playlists"
                                        aria-label="Export Playlists"
                                        onClick={() => {
                                            setActionsMenuOpen(false);
                                            setUIFlag(UIFlags.Export);
                                        }}
                                    >
                                        <i className="md-icon button-icon button-icon-left" aria-hidden="true">arrow_circle_down</i>
                                    </button>
                                    <button
                                        type="button"
                                        className="app-menu-action app-menu-action-secondary"
                                        title="Import Playlists"
                                        aria-label="Import Playlists"
                                        onClick={() => {
                                            setActionsMenuOpen(false);
                                            setUIFlag(UIFlags.Import);
                                        }}
                                    >
                                        <i className="md-icon button-icon button-icon-left" aria-hidden="true">arrow_circle_up</i>
                                    </button>
                                    <button
                                        type="button"
                                        className="app-menu-action app-menu-action-secondary"
                                        title="Starter templates"
                                        aria-label="Starter templates"
                                        onClick={() => {
                                            setActionsMenuOpen(false);
                                            setUIFlag(UIFlags.Templates);
                                        }}
                                    >
                                        <i className="md-icon button-icon button-icon-left" aria-hidden="true">bookmark</i>
                                    </button>
                                </div>
                                <button
                                    type="button"
                                    className="playlist-action-toggle"
                                    title="Playlist actions"
                                    aria-label="Playlist actions"
                                    aria-expanded={actionsMenuOpen}
                                    aria-controls="playlist-action-buttons"
                                    onClick={() => setActionsMenuOpen(true)}
                                >
                                    <i className="md-icon" aria-hidden="true">menu</i>
                                </button>
                            </div>
                        </div>
                    )}

                    <ToastContainer containerId='appToast' />

                    {(loaded && appContext.getPlaylists().length === 0) && (
                        <>
                            <Inline>
                                <b><u>Welcome to Smart Playlist!</u></b>
                            </Inline>
                            <Inline>
                                <p>You currently do not have any smart playlists or collections added,
                                    to do so, select <b>'Add New Playlist'</b> from the menu on the right.
                                    <i className="md-icon" style={{ fontSize: "x-large" }}>pending</i></p>
                            </Inline>
                        </>
                    )}

                    {!loaded && (
                        <div className='app-container'>
                            <BeatLoader loading={true} color='green' />
                        </div>
                    )}

                    <div className="verticalSection verticalSection-extrabottompadding app-container">
                        <PlaylistList onDistribute={setDistributePlaylist} />
                    </div>

                    {distributePlaylist && (
                        <DistributePlaylistModal
                            playlist={distributePlaylist}
                            users={appContext.getAppData().users}
                            onClose={() => setDistributePlaylist(null)}
                            onComplete={() => {
                                setDistributePlaylist(null);
                                reset();
                                loadPlaylists();
                            }}
                        />
                    )}

                    {editedPlaylist && (
                        <Modal
                            confirmLabel="Save"
                            confirmDropdownItem={{
                                icon: 'bookmark',
                                label: 'Save as template',
                                onClick: () => {
                                    setTemplateName(editedPlaylist.name);
                                    setTemplateDescription('');
                                    setSaveTemplateOpen(true);
                                }
                            }}
                            onClose={() => { dismissToast(); discardPlaylist(); }}
                            title={isNewPlaylist(editedPlaylist.id) ? 'Add Playlist' : 'Edit Playlist'}
                            onConfirm={() => { dismissToast(); savePlaylist(); }}
                        >
                            <PlaylistContext.Provider
                                value={createPlaylistContextValue(
                                    editedPlaylist,
                                    appDispatcher,
                                    appContext,
                                )}
                            >
                                <PlaylistEditor />
                            </PlaylistContext.Provider>
                        </Modal>
                    )}
                    {editedPlaylist && saveTemplateOpen && (
                        <Modal
                            title="Save as template"
                            confirmLabel={savingTemplate ? 'Saving...' : 'Save template'}
                            confirmDisable={savingTemplate || !templateName.trim() || !templateDescription.trim()}
                            onClose={() => {
                                if (!savingTemplate) setSaveTemplateOpen(false);
                            }}
                            onConfirm={async () => {
                                setSavingTemplate(true);
                                const name = templateName.trim();
                                const description = templateDescription.trim();
                                const existingTemplateIds = new Set(starterTemplates.map(template => template.id));
                                let savedTemplate: SavedStarterTemplate | undefined;
                                try {
                                    savedTemplate = await saveUserStarterTemplate(
                                        name,
                                        description,
                                        getAppPlaylistForPlaylist(editedPlaylist),
                                    );
                                } catch (error) {
                                    showError({ label: 'Error saving template', content: error, modal: true });
                                    setSavingTemplate(false);
                                    return;
                                }

                                if (savedTemplate) {
                                    setStarterTemplates(current => [...current, savedTemplate]);
                                } else {
                                    try {
                                        const appData = await loadAppData(props.appId);
                                        const refreshedTemplates = appData.starterTemplates || [];
                                        if (!refreshedTemplates.some(template =>
                                            template.name === name && !existingTemplateIds.has(template.id)))
                                            throw new Error('The new template did not appear in the refreshed list.');

                                        setStarterTemplates(refreshedTemplates);
                                    } catch (error) {
                                        setSaveTemplateOpen(false);
                                        showError({
                                            label: 'Template save could not be verified',
                                            content: error,
                                            modal: false
                                        });
                                        setSavingTemplate(false);
                                        return;
                                    }
                                }
                                showInfo(`Saved "${name}" as a template.`, false);
                                setSaveTemplateOpen(false);
                                setSavingTemplate(false);
                            }}
                        >
                            <div className="playlist-editor-template-field">
                                <label htmlFor="starter-template-name">
                                    Template name <span aria-hidden="true">*</span>
                                </label>
                                <Input
                                    id="starter-template-name"
                                    value={templateName}
                                    maxLength={100}
                                    required={true}
                                    aria-required="true"
                                    onChange={event => setTemplateName(event.currentTarget.value)}
                                />
                            </div>
                            <div className="playlist-editor-template-field">
                                <label htmlFor="starter-template-description">
                                    Description <span aria-hidden="true">*</span>
                                </label>
                                <Input
                                    id="starter-template-description"
                                    value={templateDescription}
                                    maxLength={250}
                                    required={true}
                                    aria-required="true"
                                    onChange={event => setTemplateDescription(event.currentTarget.value)}
                                />
                            </div>
                        </Modal>
                    )}

                    {viewPlaylistInfo && (
                        <Modal
                            confirmLabel='Close'
                            title={`Playlist detail for ${viewPlaylistInfo.name}`}
                            onClose={() => discardPlaylist()}
                            onConfirm={() => discardPlaylist()}
                        >
                            <PlaylistDetail
                                playlist={viewPlaylistInfo}
                            />
                        </Modal>
                    )}

                    {sortJobPlaylist && (
                        <Modal
                            confirmLabel="Save"
                            onClose={() => discardPlaylist()}
                            title={`Edit Sort Job for ${sortJobPlaylist.name}`}
                            onConfirm={() => saveSortJob()}
                        >
                            <PlaylistContext.Provider
                                value={createPlaylistContextValue(
                                    sortJobPlaylist,
                                    appDispatcher,
                                    appContext,
                                )}
                            >
                                <SortJobEditor />
                            </PlaylistContext.Provider>
                        </Modal>
                    )}

                    {confirmation && (
                        <Confirmation
                            {...confirmation}
                            onNo={(data) => discardPlaylist()}
                            onYes={(data) => {
                                confirmation.onYes(data);
                            }}
                        >
                        </Confirmation>
                    )}

                    {uiFlag === UIFlags.Export && (
                        <Export
                            playlists={appContext.getPlaylists()}
                            onClose={() => setUIFlag(UIFlags.None)}
                            onConfirm={(ids) => doUIFlagResponse(() => {
                                if (ids.length !== 0)
                                    openUrl(`../smartplaylist/export/${window.btoa(ids.join(','))}`, false);
                            }, 'Error exporting')}
                        />
                    )}

                    {uiFlag === UIFlags.Import && (
                        <Import
                            onClose={() => setUIFlag(UIFlags.None)}
                            onConfirm={(response) => doUIFlagResponse(() => {
                                if (response.success) {
                                    new Promise<void>((res) => {
                                        showInfo('Import successful: ' + response.response, false);
                                        res();
                                    }).then(() => {
                                        reset();
                                        loadPlaylists();
                                    });
                                } else
                                    throw Error(response.error);

                            }, 'Error importing')}
                        />
                    )}
                    {uiFlag === UIFlags.Templates && (
                        <StarterTemplatesModal
                            savedTemplates={starterTemplates}
                            onClose={() => setUIFlag(UIFlags.None)}
                            onSelect={playlist => {
                                setUIFlag(UIFlags.None);
                                appContext.addNewPlaylist(playlist);
                            }}
                            onDeleteTemplate={async templateId => {
                                try {
                                    await deleteUserStarterTemplate(templateId);
                                    setStarterTemplates(current =>
                                        current.filter(template => template.id !== templateId));
                                } catch (error) {
                                    showError({
                                        label: 'Error deleting template',
                                        content: error,
                                        modal: false
                                    });
                                }
                            }}
                        />
                    )}
                </AppContext.Provider>
                <div
                    className="app-version-watermark"
                    aria-label={`Smart Playlist version ${version}`}
                    title={`Smart Playlist v${version}`}
                    style={{
                        position: 'fixed',
                        right: '1rem',
                        bottom: '0.75rem',
                        zIndex: 2,
                        color: 'var(--theme-text-color, #111)',
                        opacity: 0.16,
                        fontSize: '0.7rem',
                        letterSpacing: '0.08em',
                        pointerEvents: 'none',
                        userSelect: 'none',
                    }}
                >
                    v{version}
                </div>
            </div>
        </>
    );
};
