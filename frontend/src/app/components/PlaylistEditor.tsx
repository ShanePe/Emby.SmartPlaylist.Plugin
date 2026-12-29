import * as React from 'react';
import { PlaylistContext } from '~/app/state/playlist/playlist.context';
import { Select } from '~/common/components/Select';
import { TreeView } from '~/common/components/TreeView/TreeView';
import { RuleTreeNodeContent } from '~/app/components/RuleTreeNodeContent';
import { Input } from '~/common/components/Input';
import { AppContext } from '~/app/state/app.context';
import { defaultGroupMatchType, RuleMatchTypes, SmartTypes, UpdateTypes, CollectionModes, SourceTypes } from '~/app/app.const';
import { Inline } from '~/common/components/Inline';
import { TreeNodeData } from '~/common/components/TreeView/types/tree';
import { RuleOrRuleGroup } from '~/app/types/rule';
import { AutoSize } from '~/common/components/AutoSize';
import { Toggle } from '~/common/components/Toggle';
import Collapsible from 'react-collapsible';
import './PlaylistEditor.css'
import { TextArea } from '~/emby/components/TextArea';
import { showError } from '~/common/helpers/utils';
import { getAppPlaylistForPlaylist } from '~/app/state/app.selectors';
import { previewSmartPlaylist, SmartPlaylistPreview } from '~/emby/app.data';
import { Modal } from '~/emby/components/Modal';
type PlaylistEditorProps = {
    onSaveAsTemplate(name: string, description: string): Promise<void>;
};

const sectionHelp = {
    setup: 'Choose the playlist type, source, and refresh behavior.\nType: Create a playlist or collection.\nEpiMode: Choose how a collection handles episodic content.\nSource Type and Source: Choose where items come from.\nName: Set the name shown in the playlist list.\nUpdate type: Choose how the playlist is refreshed.\nMonitor: For shuffle modes, watch library changes between scheduled rebuilds; this has a performance cost.',
    sorting: 'Control item order and optional playlist size limits.\nSort by: Turn ordering on or off.\nSort order: Choose the field and direction used to order items. Depending on update type, this sorts new items or the full playlist.\nLimited: Turn the maximum item count on or off.\nMax items: Set the maximum number of items.\nLimit Order: Choose which items are kept when the limit is reached.',
    grouping: 'Apply per-series next-up selection and optional per-group caps after rules match items.\nNext Up per Series: Keep only the next unplayed episode for each series, based on the current user\'s playback history.\nSkip specials: Exclude season 0 episodes from next-up selection.\nCap by: Group items by the selected category; None disables the cap.\nMax per group: Keep up to this many items in each group. 0 means no cap.',
    rules: 'Rules determine which library items match the playlist.\nEach rule has a field, condition, and value. All groups require every child rule to match; Any groups require at least one.',
    notes: 'Save a reminder or description with this playlist. Notes do not change which items match.'
};


export const PlaylistEditor: React.FC<PlaylistEditorProps> = ({ onSaveAsTemplate }) => {
    const playlistContext = React.useContext(PlaylistContext);
    const appContext = React.useContext(AppContext);
    const { updateBasicData, changeExpand, isShuffleUpdateType } = playlistContext;
    const rulesTree = playlistContext.getRulesTree();
    const basicData = playlistContext.getBasicData();
    const ordersBy = appContext.getOrdersBy();
    var sourceItems = appContext.getSourcesFor(basicData.sourceType);
    const groupOptions = basicData.groupOptions || {
        nextUpPerSeries: false,
        skipSpecialsInNextUp: true,
        groupBy: 'None',
        maxItemsPerGroup: 0
    };
    const [preview, setPreview] = React.useState<SmartPlaylistPreview | null>(null);
    const [previewLoading, setPreviewLoading] = React.useState(false);
    const [saveAsTemplateOpen, setSaveAsTemplateOpen] = React.useState(false);
    const [templateName, setTemplateName] = React.useState('');
    const [templateDescription, setTemplateDescription] = React.useState('');
    const [savingTemplate, setSavingTemplate] = React.useState(false);

    return (
        <>
            <div className="playlist-editor-template-actions">
                <button
                    type="button"
                    className="emby-button"
                    onClick={() => {
                        setTemplateName(basicData.name);
                        setTemplateDescription('');
                        setSaveAsTemplateOpen(true);
                    }}
                >
                    Save as template
                </button>
            </div>
            <Collapsible
                trigger={<SectionTrigger title="Setup" helpText={sectionHelp.setup} />}
                open={basicData.uiSections.setup}
                openedClassName='Window_look'
                contentOuterClassName={basicData.uiSections.setup ? '' : 'Hide_window'}
                onTriggerOpening={() => updateBasicData({
                    uiSections: {
                        ...basicData.uiSections,
                        setup: true
                    },
                })
                }
                onTriggerClosing={() => updateBasicData({
                    uiSections: {
                        ...basicData.uiSections,
                        setup: false
                    },
                })
                }

            >
                <Inline>
                    <Select
                        label="Type:"
                        title="Choose whether this smart playlist creates a playlist or a collection."
                        values={SmartTypes.map(x => x)}
                        value={basicData.smartType}
                        onChange={newVal => {
                            updateBasicData({
                                smartType: newVal
                            })
                        }}
                        style={{ width: '120px' }}
                    />
                    {basicData.smartType === "Collection" && <Select
                        label='EpiMode:'
                        title="Choose how this collection handles episodic content."
                        values={CollectionModes.map(x => x)}
                        value={basicData.collectionMode}
                        onChange={newVal =>
                            updateBasicData({
                                collectionMode: newVal
                            })
                        }
                        style={{ width: '100px' }}
                    />}
                    <Select
                        label='Source Type'
                        title="Choose where this playlist gets its items."
                        values={SourceTypes.map(x => x)}
                        value={basicData.sourceType}
                        onChange={newVal => {
                            sourceItems = appContext.getSourcesFor(newVal);
                            updateBasicData({
                                sourceType: newVal,
                                source: sourceItems[0],
                                monitorMode: false
                            });
                        }}
                        style={{ width: '150px' }}
                    />
                    {basicData.sourceType !== SourceTypes[0] && <Select
                        label='Source'
                        title="Choose the source playlist or collection."
                        values={sourceItems.map(x => x.name)}
                        value={basicData.source.name}
                        onChange={newVal => updateBasicData({
                            source: sourceItems.filter(x => x.name === newVal)[0]
                        })}
                    />}
                    <Input
                        maxWidth={true}
                        value={basicData.name}
                        label="Name:"
                        title="Set the name shown in the playlist list."
                        onChange={e =>
                            updateBasicData({
                                name: e.target.value,
                            })
                        }
                    />
                    <Select
                        label="Update type:"
                        title="Choose when and how this playlist is refreshed."
                        values={UpdateTypes.map(x => x)}
                        value={basicData.updateType}
                        onChange={newVal => {
                            updateBasicData({
                                updateType: newVal,
                            });

                            if (!isShuffleUpdateType()) {
                                updateBasicData({
                                    monitorMode: false
                                })
                            }
                        }}
                        style={{ width: '120px' }}
                    />
                    {(isShuffleUpdateType()) && (
                        <Toggle
                            id='Toggle-Monitor-Mode'
                            label='Monitor'
                            checked={basicData.monitorMode}
                            labelTooltip='For shuffle modes, monitor will monitor library changes and include/exclude items between scheduled rebuilds. (Performance hit)'
                            onToggled={c => {
                                updateBasicData({
                                    monitorMode: c
                                })
                            }} />
                    )}
                </Inline>
            </Collapsible>
            <Collapsible
                trigger={<SectionTrigger title="Sorting" helpText={sectionHelp.sorting} />}
                open={basicData.uiSections.sort}
                openedClassName='Window_look'
                contentOuterClassName={basicData.uiSections.sort ? '' : 'Hide_window'}
                onTriggerOpening={() => updateBasicData({
                    uiSections: {
                        ...basicData.uiSections,
                        sort: true
                    },
                })
                }
                onTriggerClosing={() => updateBasicData({
                    uiSections: {
                        ...basicData.uiSections,
                        sort: false
                    },
                })
                }
            >
                <Inline>
                    {(basicData.smartType === "Playlist" && basicData.updateType !== 'Live') && (
                        <>
                            <Toggle
                                id="Toggle-Sort"
                                label='Sort by:'
                                checked={basicData.newItemOrder.hasSort}
                                labelTooltip={isShuffleUpdateType() ? 'Sort all items by' : 'Sort newly added items by'}
                                onToggled={c => {
                                    updateBasicData({
                                        newItemOrder: {
                                            ...basicData.newItemOrder,
                                            hasSort: c,
                                            orderBy: ordersBy[0]
                                        }
                                    })
                                    if (c)
                                        updateBasicData({
                                            limit: {
                                                ...basicData.limit,
                                                hasLimit: false
                                            }
                                        })

                                }}
                            />
                            <Select
                                label={isShuffleUpdateType() ? 'Sort all items by:' : 'Sort newly added items by:'}
                                title="Choose the sort field and direction."
                                disabled={!basicData.newItemOrder.hasSort}
                                maxWidth={true}
                                values={ordersBy}
                                value={basicData.newItemOrder.orderBy}
                                onChange={newVal =>
                                    updateBasicData({
                                        newItemOrder: {
                                            ...basicData.newItemOrder,
                                            orderBy: newVal,
                                        },
                                    })
                                }
                            />

                        </>
                    )}
                    <Toggle
                        id="Toggle-Limit"
                        label='Limited:'
                        checked={basicData.limit.hasLimit}
                        labelTooltip='Limit the number of items kept after ordering by Limit Order.'
                        onToggled={c => {
                            updateBasicData({
                                limit: {
                                    ...basicData.limit,
                                    hasLimit: c,
                                    orderBy: ordersBy[0]
                                }
                            })

                            if (c)
                                updateBasicData({
                                    newItemOrder: {
                                        ...basicData.newItemOrder,
                                        hasSort: false
                                    }
                                })

                        }}
                    />
                    <Input
                        disabled={!basicData.limit.hasLimit}
                        maxWidth={true}
                        value={basicData.limit.maxItems}
                        label="Max items:"
                        title="Set the maximum number of items in the playlist."
                        type="number"
                        onBlur={e =>
                            updateBasicData({
                                limit: {
                                    ...basicData.limit,
                                    maxItems: Number(e.target.value)
                                },
                            })
                        }
                    />
                    <Select
                        disabled={!basicData.limit.hasLimit}
                        maxWidth={true}
                        values={ordersBy}
                        label="Limit Order:"
                        title="Choose which items are kept when the maximum is reached."
                        value={basicData.limit.orderBy}
                        onChange={newVal =>
                            updateBasicData({
                                limit: {
                                    ...basicData.limit,
                                    orderBy: newVal,
                                },
                            })
                        }
                    />
                </Inline>
            </Collapsible>
            <Collapsible
                trigger={<SectionTrigger title="Grouping" helpText={sectionHelp.grouping} />}
                open={basicData.uiSections.grouping}
                openedClassName='Window_look'
                contentOuterClassName={basicData.uiSections.grouping ? '' : 'Hide_window'}
                onTriggerOpening={() => updateBasicData({
                    uiSections: {
                        ...basicData.uiSections,
                        grouping: true,
                        groupingStateInitialized: true
                    },
                })}
                onTriggerClosing={() => updateBasicData({
                    uiSections: {
                        ...basicData.uiSections,
                        grouping: false,
                        groupingStateInitialized: true
                    },
                })}
            >
                <div className="playlist-editor-grouping-grid">
                    <Toggle
                        id="Toggle-Next-Up-Per-Series"
                        label="Next Up per Series"
                        labelPos="right"
                        labelTooltip="Keep only the next unplayed episode for each series, based on the current user's playback history."
                        checked={groupOptions.nextUpPerSeries}
                        onToggled={checked => updateBasicData({
                            groupOptions: { ...groupOptions, nextUpPerSeries: checked }
                        })}
                    />
                    {groupOptions.nextUpPerSeries && (
                        <Toggle
                            id="Toggle-Skip-Specials"
                            label="Skip specials"
                            labelPos="right"
                            labelTooltip="Exclude season 0 episodes from next-up selection."
                            checked={groupOptions.skipSpecialsInNextUp}
                            onToggled={checked => updateBasicData({
                                groupOptions: { ...groupOptions, skipSpecialsInNextUp: checked }
                            })}
                        />
                    )}
                    <Select
                        label="Cap by:"
                        title="Group matching items by this category before applying the per-group cap."
                        values={['None', 'Series', 'Album', 'Artist', 'Director', 'Genre', 'Studio']}
                        value={groupOptions.groupBy}
                        onChange={value => updateBasicData({
                            groupOptions: { ...groupOptions, groupBy: value }
                        })}
                    />
                    <Input
                        label="Max per group:"
                        title="Keep up to this many items in each group. Set to 0 for no cap."
                        type="number"
                        min={0}
                        disabled={groupOptions.groupBy === 'None'}
                        value={groupOptions.maxItemsPerGroup}
                        onBlur={event => updateBasicData({
                            groupOptions: {
                                ...groupOptions,
                                maxItemsPerGroup: Math.max(0, Number(event.target.value))
                            }
                        })}
                    />
                </div>
            </Collapsible>
            <Collapsible
                trigger={<SectionTrigger title="Rules" helpText={sectionHelp.rules} />}
                open={basicData.uiSections.rules}
                openedClassName='Window_look'
                contentOuterClassName={basicData.uiSections.rules ? '' : 'Hide_window'}
                onTriggerOpening={() => updateBasicData({
                    uiSections: {
                        ...basicData.uiSections,
                        rules: true
                    },
                })
                }
                onTriggerClosing={() => updateBasicData({
                    uiSections: {
                        ...basicData.uiSections,
                        rules: false
                    },
                })
                }
            >
                <TreeView
                    data={rulesTree}
                    renderNodeContent={nodeData => <RuleTreeNodeContent node={nodeData} />}
                    onExpandedChange={(node, isExpanded) => changeExpand(node, isExpanded)}
                    overrides={{
                        Node: {
                            props: {
                                overrides: {
                                    ContentContainer: {
                                        props: {
                                            renderGroupHeader: nodeData => (
                                                <GroupContentHeader node={nodeData} />
                                            ),
                                        },
                                    },
                                },
                            },
                        },
                    }}
                />
            </Collapsible>
            <section className="smart-playlist-preview" aria-labelledby="smart-playlist-preview-title">
                <div className="smart-playlist-preview-header">
                    <div>
                        <h3 id="smart-playlist-preview-title">Dry-run preview</h3>
                        <p>Check matching without saving or updating the playlist.</p>
                    </div>
                    <button
                        type="button"
                        className="emby-button"
                        disabled={previewLoading}
                        onClick={async () => {
                            setPreviewLoading(true);
                            setPreview(null);
                            try {
                                const response = await previewSmartPlaylist(
                                    getAppPlaylistForPlaylist(playlistContext.getPlaylist())
                                );
                                if (!response.success)
                                    throw new Error(response.error || 'Preview failed.');
                                setPreview(response.response);
                            } catch (error) {
                                showError({ label: 'Preview error', content: error, modal: false });
                            } finally {
                                setPreviewLoading(false);
                            }
                        }}
                    >
                        {previewLoading ? 'Previewing...' : 'Run preview'}
                    </button>
                </div>
                {preview && (
                    <div className="smart-playlist-preview-results" aria-live="polite">
                        <div className="smart-playlist-preview-summary">
                            <div><span>Candidates</span><strong>{preview.totalCandidates}</strong></div>
                            <div><span>Matched before grouping</span><strong>{preview.matchedBeforeGrouping}</strong></div>
                            <div><span>Final items</span><strong>{preview.finalCount}</strong></div>
                            <div><span>Duration</span><strong>{preview.durationMs} ms</strong></div>
                        </div>
                        {preview.ruleBreakdown.length > 0 && (
                            <div className="smart-playlist-preview-breakdown">
                                <h4>Rule breakdown</h4>
                                <ul>
                                {preview.ruleBreakdown.map((rule, index) => (
                                    <li key={`${rule.ruleLabel}-${index}`}>
                                        {rule.ruleLabel}: {rule.matchedCount}/{rule.totalEvaluated}
                                    </li>
                                ))}
                                </ul>
                            </div>
                        )}
                        {preview.items.length > 0 && (
                            <div className="smart-playlist-preview-items">
                                <h4>Matching items (up to 200)</h4>
                                <ul>
                                    {preview.items.map(item => (
                                        <li key={item.id}>
                                            {item.name}{item.year ? ` (${item.year})` : ''}
                                            {item.seriesName ? ` - ${item.seriesName}` : ''}
                                        </li>
                                    ))}
                                </ul>
                            </div>
                        )}
                    </div>
                )}
            </section>
            <Collapsible
                trigger={<SectionTrigger title="Notes" helpText={sectionHelp.notes} />}
                open={basicData.uiSections.notes}
                openedClassName='Window_look'
                contentOuterClassName={basicData.uiSections.notes ? '' : 'Hide_window'}
                onTriggerOpening={() => updateBasicData({
                    uiSections: {
                        ...basicData.uiSections,
                        notes: true
                    },
                })
                }
                onTriggerClosing={() => updateBasicData({
                    uiSections: {
                        ...basicData.uiSections,
                        notes: false
                    },
                })
                }
            >
                <TextArea
                    html={basicData.notes}
                    onValueChange={(html) => {
                        updateBasicData({
                            notes: html
                        })
                    }}
                    onError={(e) => {
                        showError({ label: "Error saving note", content: e, modal: true });
                    }}
                />
            </Collapsible>
            {saveAsTemplateOpen && (
                <Modal
                    title="Save as template"
                    confirmLabel={savingTemplate ? 'Saving...' : 'Save template'}
                    confirmDisable={savingTemplate || !templateName.trim()}
                    onClose={() => {
                        if (!savingTemplate) setSaveAsTemplateOpen(false);
                    }}
                    onConfirm={async () => {
                        setSavingTemplate(true);
                        try {
                            await onSaveAsTemplate(templateName.trim(), templateDescription.trim());
                            setSaveAsTemplateOpen(false);
                        } catch (error) {
                            showError({ label: 'Error saving template', content: error, modal: true });
                        } finally {
                            setSavingTemplate(false);
                        }
                    }}
                >
                    <div className="playlist-editor-template-field">
                        <label htmlFor="starter-template-name">Template name</label>
                        <Input
                            id="starter-template-name"
                            value={templateName}
                            maxLength={100}
                            onChange={event => setTemplateName(event.currentTarget.value)}
                        />
                    </div>
                    <div className="playlist-editor-template-field">
                        <label htmlFor="starter-template-description">Description</label>
                        <Input
                            id="starter-template-description"
                            value={templateDescription}
                            maxLength={250}
                            onChange={event => setTemplateDescription(event.currentTarget.value)}
                        />
                    </div>
                </Modal>
            )}
        </>
    );
};

type SectionTriggerProps = {
    title: string;
    helpText: string;
};

const SectionTrigger: React.FC<SectionTriggerProps> = ({ title, helpText }) => (
    <div className="playlist-editor-section-trigger">
        <span>{title}</span>
        <button
            type="button"
            className="playlist-editor-section-help paper-icon-button-light"
            title={helpText}
            aria-label={`Help for ${title}`}
            onClick={event => event.stopPropagation()}
        >
            <i className="md-icon">help_outline</i>
        </button>
    </div>
);

const GroupContentHeader: React.FC<{ node: TreeNodeData<RuleOrRuleGroup> }> = props => {
    const playlistContext = React.useContext(PlaylistContext);
    const nodeData = props.node.data;
    return (
        <>
            {nodeData.kind === 'ruleGroup' && (
                <AutoSize>
                    <Select
                        title='All items need to match under an "All" group but only one needs to match in an "Any" group for the item to be matched successfully'
                        values={RuleMatchTypes.map(x => x)}
                        value={nodeData.matchMode || defaultGroupMatchType}
                        onChange={newVal => playlistContext.changeMatchMode(nodeData, newVal)}
                    />
                </AutoSize>
            )}
        </>
    );
};
