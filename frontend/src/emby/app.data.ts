import { AppData, AppPlaylist, HierarchyString, SavedStarterTemplate, Upload } from '~/app/types/appData';
import camelcaseKeys = require('camelcase-keys');
import { parseDate } from '~/common/helpers/date';
import { convertObjectPropValues } from '~/common/helpers/object';
import { Playlist, PlaylistInfo, ServerResponse } from '~/app/types/playlist';
import { toBase64 } from '~/common/helpers/utils';

type ApiClient = {
    getPluginConfiguration<TConfig>(pluginId: string): Promise<TConfig>;
    updatePluginConfiguration<TConfig>(pluginId: string, config: TConfig): Promise<any>;
    getImageUrl(
        itemId: string,
        options?: { type?: string; maxWidth?: number; maxHeight?: number; quality?: number }
    ): string;
    serverId(): string;
    deviceId(): string;
    accessToken(): string;
    appVersion(): string;
    deviceName(): string;
    appName(): string;
    ajax<T = any>(request: any): Promise<T>;
};

export const version = "3.1.3.41030-ui39";

declare global {
    // tslint:disable-next-line:interface-name
    interface Window {
        Dashboard: any;
        ApiClient: ApiClient;
    }
}

export function convertResponse<T>(data: T): T {
    data = camelcaseKeys(data, {
        deep: true,
    }) as T;

    convertObjectPropValues(data, o => parseDate(o));
    return data;
}

function getContextPath() {
    var ctx = window.location.pathname,
        path = '/' !== ctx ? ctx.substring(0, ctx.indexOf('/', 1) + 1) : ctx;
    return path + (/\/$/.test(path) ? '' : '/');
}

export const loadAppData = async (appId: string): Promise<AppData> => {
    let appData = await window.ApiClient.ajax<AppData>(
        {
            url: `../smartplaylist/appData?v=${version}`,
            type: 'GET',
            headers: {
                Accept: 'application/json',
                'Content-Type': 'application/json',
            },
            contentType: 'application/json',
            dataType: 'json',
        }
    );

    return new Promise<AppData>(res => {
        res({
            appId: appId,
            ...convertResponse<AppData>(appData),
        });
    });
};

export const saveAppPlaylist = async (playlist: AppPlaylist, sortJobSave: boolean): Promise<ServerResponse<Playlist>> => {
    let response = await window.ApiClient.ajax<ServerResponse<Playlist>>(
        {
            url: `../smartplaylist${sortJobSave ? "/sort" : ""}?v=${version}`,
            type: 'POST',
            headers: {
                Accept: 'application/json',
                'Content-Type': 'application/json',
            },
            data: JSON.stringify(playlist),
            contentType: 'application/json',
            dataType: 'json',
        }
    );
    return new Promise<ServerResponse<Playlist>>(res => {
        res(convertResponse<ServerResponse<Playlist>>(response))
    })
};

export const saveUserStarterTemplate = async (
    name: string,
    description: string,
    playlist: AppPlaylist,
): Promise<SavedStarterTemplate | undefined> => {
    const response = await window.ApiClient.ajax<string>({
        url: `../smartplaylist/templates?v=${version}`,
        type: 'POST',
        headers: {
            Accept: 'application/json',
            'Content-Type': 'application/json',
        },
        data: JSON.stringify({ name, description, playlist }),
        contentType: 'application/json',
        dataType: 'text',
    });
    if (!response)
        return undefined;

    const result = convertResponse(JSON.parse(response) as ServerResponse<SavedStarterTemplate>);
    if (!result.success || !result.response)
        throw new Error(result.error || 'The template could not be saved.');

    return result.response;
};

export const deleteUserStarterTemplate = async (templateId: string): Promise<void> => {
    await window.ApiClient.ajax({
        url: `../smartplaylist/templates/${templateId}/delete?v=${version}`,
        type: 'DELETE',
        headers: {
            Accept: 'application/json'
        },
    });
};

export const deletePlaylist = async (playlistId: string, keep: boolean): Promise<any> => {
    return window.ApiClient.ajax(
        {
            url: `../smartplaylist/${playlistId}/${keep}?v=${version}`,
            type: 'DELETE',
        }
    );
};

export const viewPlaylist = async (playlistId: string, execute: boolean): Promise<PlaylistInfo> => {
    let playlistInfo = await window.ApiClient.ajax<PlaylistInfo>(
        {
            url: `../smartplaylist/info/${playlistId}?v=${version}`,
            type: execute ? 'POST' : 'GET',
            headers: {
                Accept: 'application/json',
                'Content-Type': 'application/json',
            },
            contentType: 'application/json',
            dataType: 'json',
        }
    );

    return new Promise<PlaylistInfo>(res => {
        res(convertResponse<PlaylistInfo>(playlistInfo));
    });
};

export const viewPlaylistLog = (playlistId: string): Promise<string> => {
    return window.ApiClient.ajax(
        {
            url: `../smartplaylist/log/${playlistId}/?v=${version}`,
            type: 'GET',
            contentType: 'text/plain',
            dataType: 'text'
        }
    );
}

export const explainPlaylistRules = async (playlist: AppPlaylist): Promise<ServerResponse<HierarchyString>> => {
    let response = await window.ApiClient.ajax(
        {
            url: `../smartplaylist/explain_rules?v=${version}`,
            type: 'POST',
            headers: {
                Accept: 'application/json',
                'Content-Type': 'application/json',
            },
            data: JSON.stringify(playlist),
            contentType: 'application/json',
            dataType: 'json',
        }
    )

    return new Promise<ServerResponse<HierarchyString>>(res => {
        res(convertResponse<ServerResponse<HierarchyString>>(response));
    });
}

export type SmartPlaylistPreview = {
    totalCandidates: number;
    matchedBeforeGrouping: number;
    finalCount: number;
    durationMs: number;
    items: Array<{
        id: string;
        internalId: number;
        name: string;
        type: string;
        seriesName?: string;
        seasonNumber?: number;
        episodeNumber?: number;
        year?: number;
        communityRating?: number;
        runtimeMinutes?: number;
    }>;
    ruleBreakdown: Array<{
        ruleLabel: string;
        matchedCount: number;
        totalEvaluated: number;
    }>;
};

export const previewSmartPlaylist = async (playlist: AppPlaylist): Promise<ServerResponse<SmartPlaylistPreview>> => {
    const response = await window.ApiClient.ajax<ServerResponse<SmartPlaylistPreview>>({
        url: `../smartplaylist/preview?v=${version}`,
        type: 'POST',
        headers: {
            Accept: 'application/json',
            'Content-Type': 'application/json',
        },
        data: JSON.stringify(playlist),
        contentType: 'application/json',
        dataType: 'json',
    });
    return convertResponse(response);
};

export type DistributePlaylistRequest = {
    sourcePlaylistId: string;
    targetUserIds: string[];
    nameTemplate: string;
    executeImmediately: boolean;
};

export type DistributePlaylistResult = {
    createdCount: number;
    updatedCount: number;
    skippedCount: number;
    targets: Array<{
        userId: string;
        userName?: string;
        playlistId?: string;
        playlistName?: string;
        action: string;
        message: string;
    }>;
};

export const distributeSmartPlaylist = async (
    request: DistributePlaylistRequest,
): Promise<ServerResponse<DistributePlaylistResult>> => {
    const response = await window.ApiClient.ajax<ServerResponse<DistributePlaylistResult>>({
        url: `../smartplaylist/distribute?v=${version}`,
        type: 'POST',
        headers: {
            Accept: 'application/json',
            'Content-Type': 'application/json',
        },
        data: JSON.stringify(request),
        contentType: 'application/json',
        dataType: 'json',
    });
    return convertResponse(response);
};

export const importFile = async (props: Upload): Promise<ServerResponse<string>> => {
    const fileDataUrl = await toBase64(props.uploadFile);
    const base64SeparatorIndex = fileDataUrl.indexOf(',');
    if (base64SeparatorIndex < 0)
        throw new Error('Failed to encode the ZIP file.');

    const payload = {
        "type": props.type,
        "uploadFile": `data:application/zip;base64,${fileDataUrl.slice(base64SeparatorIndex + 1)}`
    }

    const responseText = await window.ApiClient.ajax<string>(
        {
            url: `../smartplaylist/import?v=${version}`,
            type: 'POST',
            headers: {
                Accept: 'application/json',
                'Content-Type': 'application/json',
            },
            data: JSON.stringify(payload),
            contentType: 'application/json',
            dataType: 'text',
        }
    );

    if (!responseText.trim())
        return { success: true, response: 'Import completed; the server returned no summary.' };

    return convertResponse<ServerResponse<string>>(JSON.parse(responseText));
}