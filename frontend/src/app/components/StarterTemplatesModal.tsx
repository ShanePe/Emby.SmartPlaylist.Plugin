import * as React from 'react';
import { AppContext } from '~/app/state/app.context';
import { SavedStarterTemplate } from '~/app/types/appData';
import { Playlist } from '~/app/types/playlist';
import { Rule, RuleCriteriaValue, RuleOrRuleGroup } from '~/app/types/rule';
import { createPlaylist } from '~/app/types/playlist.factory';
import { createTreeViewData } from '~/common/components/TreeView/types/tree.factory';
import { TreeViewData } from '~/common/components/TreeView/types/tree';
import { Guid } from '~/common/helpers/guid';
import { Modal } from '~/emby/components/Modal';
import './StarterTemplatesModal.css';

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
        description: 'Items added to the library in the last 30 days. Adjust the rolling window in Rules.',
        criteriaName: 'Date Added',
        operatorName: 'is in the last',
        value: { kind: 'lastPeriod', value: 30, periodType: 'days' }
    },
    {
        id: 'annual-seasonal',
        name: 'Annual Seasonal',
        description: 'A recurring seasonal window from December 1 through January 5. Edit the dates in Rules.',
        criteriaName: 'Current Date',
        operatorName: 'is in annual period',
        value: { kind: 'annualDateRange', fromMonth: 12, fromDay: 1, toMonth: 1, toDay: 5 }
    },
    {
        id: 'unwatched',
        name: 'Unwatched',
        description: 'Items not marked played for the selected user.',
        criteriaName: 'Played',
        operatorName: 'is false',
        value: { kind: 'bool', value: false }
    },
    {
        id: 'favorites',
        name: 'Favorites',
        description: 'Items marked as favorites by the selected user.',
        criteriaName: 'Favorite',
        operatorName: 'is',
        value: { kind: 'listValue', value: 'Favorite', numValue: 0 }
    },
    {
        id: 'recently-played',
        name: 'Recently Played',
        description: 'Items played by the selected user in the last 30 days. Adjust the window in Rules.',
        criteriaName: 'Last Played',
        operatorName: 'is in the last',
        value: { kind: 'lastPeriod', value: 30, periodType: 'days' }
    },
    {
        id: 'highly-rated',
        name: 'Highly Rated',
        description: 'Items with a community rating above 7. Adjust the rating in Rules.',
        criteriaName: 'Rating (Community)',
        operatorName: 'is greater than',
        value: { kind: 'number', value: 7 }
    }
];

const cloneCriteriaValue = (value: RuleCriteriaValue['value']): RuleCriteriaValue['value'] => {
    switch (value.kind) {
        case 'date':
            return { ...value, value: new Date(value.value.getTime()) };
        case 'dateRange':
            return {
                ...value,
                from: new Date(value.from.getTime()),
                to: new Date(value.to.getTime())
            };
        case 'listValueRange':
            return { ...value, from: { ...value.from }, to: { ...value.to } };
        default:
            return { ...value };
    }
};

type StarterTemplatesModalProps = {
    savedTemplates: SavedStarterTemplate[];
    onClose(): void;
    onSelect(playlist: Playlist): void;
    onDeleteTemplate(templateId: string): Promise<void>;
};

export const StarterTemplatesModal: React.FC<StarterTemplatesModalProps> = ({
    savedTemplates,
    onClose,
    onSelect,
    onDeleteTemplate
}) => {
    const appContext = React.useContext(AppContext);
    const [deleteTemplateId, setDeleteTemplateId] = React.useState<string | null>(null);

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

    const createFromSavedTemplate = (template: SavedStarterTemplate): Playlist => {
        const source = template.playlist;
        const tree = createTreeViewData(source.rulesTree);
        const idMap: { [key: string]: string } = {};
        Object.keys(tree.byId).forEach(id => {
            idMap[id] = Guid.newGuid();
        });

        const byId: TreeViewData<RuleOrRuleGroup>['byId'] = {};
        Object.values(tree.byId).forEach(node => {
            const id = idMap[node.id];
            let data = node.data;
            if (data?.kind === 'rule') {
                data = {
                    ...data,
                    id,
                    criteria: {
                        ...data.criteria,
                        operator: { ...data.criteria.operator },
                        value: cloneCriteriaValue(data.criteria.value)
                    }
                };
            } else if (data) {
                data = { ...data, id };
            }

            byId[id] = {
                ...node,
                id,
                children: node.children.map(childId => idMap[childId]),
                data
            };
        });

        const playlist: Playlist = {
            ...source,
            id: Guid.newGuid(),
            name: template.name,
            internalId: -1,
            imageId: undefined,
            priorNames: [],
            rulesTree: {
                byId,
                rootIds: tree.rootIds.map(id => idMap[id])
            },
            sortJob: source.sortJob && {
                enabled: source.sortJob.enabled,
                updateType: source.sortJob.updateType,
                orderBy: source.sortJob.orderBy,
                thenBys: source.sortJob.thenBys ? [...source.sortJob.thenBys] : undefined
            },
            uiSections: { ...source.uiSections },
            groupOptions: source.groupOptions && { ...source.groupOptions }
        };
        return playlist;
    };

    return (
        <Modal
            title="Starter templates"
            confirmLabel="Close"
            onClose={onClose}
            onConfirm={onClose}
        >
            <section className="starter-templates-section">
                <h3>Built-in templates</h3>
                {templates.map(template => (
                    <button
                        key={template.id}
                        type="button"
                        className="emby-button starter-template-button starter-template-card starter-template-built-in"
                        onClick={() => onSelect(createFromTemplate(template))}
                    >
                        <strong>{template.name}</strong>
                        <div>{template.description}</div>
                    </button>
                ))}
            </section>
            <section className="starter-templates-section">
                <h3>Your templates</h3>
                {savedTemplates.length === 0 && (
                    <p>Save a playlist as a template from the editor to see it here.</p>
                )}
                {savedTemplates.map(template => (
                    <div key={template.id} className="starter-template-card starter-template-custom">
                        <div className="starter-template-row">
                            <button
                                type="button"
                                className="emby-button starter-template-button"
                                onClick={() => onSelect(createFromSavedTemplate(template))}
                            >
                                <strong>{template.name}</strong>
                                <div>{template.description}</div>
                            </button>
                            <button
                                type="button"
                                className="emby-button starter-template-delete-button"
                                aria-label={`Delete ${template.name} template`}
                                aria-expanded={deleteTemplateId === template.id}
                                title={`Delete ${template.name} template`}
                                onClick={() => setDeleteTemplateId(
                                    deleteTemplateId === template.id ? null : template.id
                                )}
                            >
                                <svg
                                    className="starter-template-delete-icon"
                                    viewBox="0 0 24 24"
                                    aria-hidden="true"
                                >
                                    <path d="M3 6h18M8 6V4h8v2M19 6l-1 14H6L5 6" />
                                    <path d="M10 11v6M14 11v6" />
                                </svg>
                            </button>
                        </div>
                        {deleteTemplateId === template.id ? (
                            <div
                                className="starter-template-delete-confirmation"
                                role="group"
                                aria-label={`Delete ${template.name} template confirmation`}
                            >
                                <span>Remove this template?</span>
                                <button
                                    type="button"
                                    className="emby-button"
                                    onClick={() => {
                                        void onDeleteTemplate(template.id).finally(() => {
                                            setDeleteTemplateId(null);
                                        });
                                    }}
                                >
                                    Confirm
                                </button>
                                <button
                                    type="button"
                                    className="emby-button"
                                    onClick={() => setDeleteTemplateId(null)}
                                >
                                    Cancel
                                </button>
                            </div>
                        ) : null}
                    </div>
                ))}
            </section>
        </Modal>
    );
};
