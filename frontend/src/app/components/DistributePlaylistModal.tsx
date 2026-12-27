import * as React from 'react';
import { Playlist } from '~/app/types/playlist';
import { User } from '~/app/types/appData';
import { Toggle } from '~/common/components/Toggle';
import { distributeSmartPlaylist } from '~/emby/app.data';
import { Input } from '~/emby/components/Input';
import { Modal } from '~/emby/components/Modal';
import { showError, showInfo } from '~/common/helpers/utils';
import './DistributePlaylistModal.css';

type DistributePlaylistModalProps = {
    playlist: Playlist;
    users: User[];
    onClose(): void;
    onComplete(): void;
};

const normalizeUserId = (userId: string): string => userId.replace(/[{}-]/g, '').toLowerCase();

export const DistributePlaylistModal: React.FC<DistributePlaylistModalProps> = ({
    playlist,
    users,
    onClose,
    onComplete
}) => {
    const [selectedUsers, setSelectedUsers] = React.useState<string[]>([]);
    const [nameTemplate, setNameTemplate] = React.useState('{name} - {username}');
    const [executeImmediately, setExecuteImmediately] = React.useState(true);
    const [saving, setSaving] = React.useState(false);
    const sourceUserId = normalizeUserId(playlist.userId || '');
    const eligibleUsers = users.filter(user => normalizeUserId(user.id) !== sourceUserId);
    const previewUser = eligibleUsers.find(user => selectedUsers.includes(user.id));
    const previewName = (nameTemplate.trim() ? nameTemplate : '{Name}')
        .replace(/\{name\}/gi, playlist.name)
        .replace(/\{username\}/gi, previewUser ? previewUser.name : 'Recipient');

    const submit = async () => {
        if (selectedUsers.length === 0) {
            showError({ label: 'Distribution error', content: 'Select at least one user.', modal: false });
            return;
        }

        setSaving(true);
        try {
            const response = await distributeSmartPlaylist({
                sourcePlaylistId: playlist.id,
                targetUserIds: selectedUsers,
                nameTemplate,
                executeImmediately
            });
            if (!response.success)
                throw new Error(response.error || 'Distribution failed.');
            const result = response.response;
            showInfo(
                `Distribution complete: ${result.createdCount} created, ${result.updatedCount} updated, ${result.skippedCount} skipped.`,
                false
            );
            onComplete();
        } catch (error) {
            showError({ label: 'Distribution error', content: error, modal: false });
        } finally {
            setSaving(false);
        }
    };

    return (
        <Modal
            title={`Distribute "${playlist.name}"`}
            confirmLabel={saving ? 'Distributing...' : 'Distribute'}
            confirmDisable={saving || selectedUsers.length === 0}
            onClose={onClose}
            onConfirm={submit}
        >
            <div className="distribute-modal">
                <p className="distribute-intro">
                    Choose who should receive a copy. Existing copies from this playlist are updated.
                </p>

                <section className="distribute-section" aria-labelledby="distribute-recipients-title">
                    <div className="distribute-section-header">
                        <h4 className="distribute-section-title" id="distribute-recipients-title">Recipients</h4>
                        <span className="distribute-section-meta">{selectedUsers.length} selected</span>
                    </div>
                    {eligibleUsers.length > 0 ? (
                        <div className="distribute-recipient-list">
                            {eligibleUsers.map(user => (
                                <Toggle
                                    key={user.id}
                                    id={`distribute-user-${user.id}`}
                                    checked={selectedUsers.includes(user.id)}
                                    label={user.name}
                                    labelPos="right"
                                    onToggled={checked => setSelectedUsers(current => checked
                                        ? current.includes(user.id) ? current : [...current, user.id]
                                        : current.filter(id => id !== user.id))}
                                />
                            ))}
                        </div>
                    ) : (
                        <p className="distribute-empty">There are no other users to receive this playlist.</p>
                    )}
                </section>

                <section className="distribute-section" aria-labelledby="distribute-name-title">
                    <h4 className="distribute-section-title" id="distribute-name-title">Name each copy</h4>
                    <Input
                        value={nameTemplate}
                        onChange={event => setNameTemplate(event.target.value)}
                        disabled={saving}
                    />
                    <p className="distribute-help">
                        Use <code>{'{name}'}</code> for the playlist name and <code>{'{username}'}</code> for the recipient.
                    </p>
                    <p className="distribute-preview">
                        Example: <strong>{previewName}</strong>
                    </p>
                </section>

                <section className="distribute-section distribute-execution">
                    <Toggle
                        id="distribute-execute-immediately"
                        checked={executeImmediately}
                        label="Execute copied playlists immediately"
                        labelPos="right"
                        onToggled={setExecuteImmediately}
                    />
                </section>
            </div>
        </Modal>
    );
};
