import * as React from 'react';
import { AppContext } from '~/app/state/app.context';
import { Playlist } from '~/app/types/playlist';
import { Rule } from '~/app/types/rule';
import { createPlaylist } from '~/app/types/playlist.factory';
import { Modal } from '~/emby/components/Modal';

type StarterTemplate = {
    id: string;
    name: string;
    description: string;
    criteriaName?: string;
    operatorName?: string;
    value?: any;
};

const templates: StarterTemplate[] = [
    {
        id: 'recently-added',
        name: 'Recently Added',
        description: 'Items added to the library in the last 30 days.',
        criteriaName: 'Date Added',
        operatorName: 'is in the last',
        value: { kind: 'lastPeriod', value: 30, periodType: 'days' }
    },
    {
        id: 'annual-seasonal',
        name: 'Annual Seasonal',
        description: 'A recurring date window, starting December 1 and ending January 5.',
        criteriaName: 'Current Date',
        operatorName: 'is in annual period',
        value: { kind: 'annualDateRange', fromMonth: 12, fromDay: 1, toMonth: 1, toDay: 5 }
    }
];

type StarterTemplatesModalProps = {
    onClose(): void;
    onSelect(playlist: Playlist): void;
};

export const StarterTemplatesModal: React.FC<StarterTemplatesModalProps> = ({ onClose, onSelect }) => {
    const appContext = React.useContext(AppContext);

    const createFromTemplate = (template: StarterTemplate) => {
        const playlist = createPlaylist();
        playlist.name = template.name;
        if (template.criteriaName) {
            const criteriaDefinition = appContext.getRulesCriteriaDefinition(template.criteriaName);
            const operator = appContext.getRuleCriteriaOperators(template.criteriaName)
                .find(item => item.name === template.operatorName);
            if (!criteriaDefinition || !operator)
                throw new Error(`The ${template.name} template is unavailable because its rule is not supported.`);

            const ruleNode = Object.values(playlist.rulesTree.byId)
                .find(node => node.data.kind === 'rule');
            const rule = ruleNode && ruleNode.data as Rule;
            if (!rule)
                throw new Error('The starter playlist rule could not be initialized.');

            rule.criteria = {
                name: criteriaDefinition.name,
                operator,
                value: template.value || operator.defaultValue,
                userId: criteriaDefinition.userId || ''
            };
        }
        return playlist;
    };

    return (
        <Modal
            title="Starter templates"
            confirmLabel="Close"
            onClose={onClose}
            onConfirm={onClose}
        >
            {templates.map(template => (
                <button
                    key={template.id}
                    type="button"
                    className="emby-button"
                    style={{ display: 'block', width: '100%', textAlign: 'left', marginBottom: '0.75em' }}
                    onClick={() => onSelect(createFromTemplate(template))}
                >
                    <strong>{template.name}</strong>
                    <div>{template.description}</div>
                </button>
            ))}
        </Modal>
    );
};
