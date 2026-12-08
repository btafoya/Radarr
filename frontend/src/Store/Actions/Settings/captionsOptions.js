import { createAction } from 'redux-actions';
import createFetchHandler from 'Store/Actions/Creators/createFetchHandler';
import createSaveHandler from 'Store/Actions/Creators/createSaveHandler';
import createSetSettingValueReducer from 'Store/Actions/Creators/Reducers/createSetSettingValueReducer';
import { createThunk } from 'Store/thunks';

//
// Variables

const section = 'settings.captionsOptions';

//
// Actions Types

export const FETCH_CAPTIONS_OPTIONS = 'settings/captionsOptions/fetchCaptionsOptions';
export const SAVE_CAPTIONS_OPTIONS = 'settings/captionsOptions/saveCaptionsOptions';
export const SET_CAPTIONS_OPTIONS_VALUE = 'settings/captionsOptions/setCaptionsOptionsValue';

//
// Action Creators

export const fetchCaptionsOptions = createThunk(FETCH_CAPTIONS_OPTIONS);
export const saveCaptionsOptions = createThunk(SAVE_CAPTIONS_OPTIONS);
export const setCaptionsOptionsValue = createAction(SET_CAPTIONS_OPTIONS_VALUE, (payload) => {
  return {
    section,
    ...payload
  };
});

//
// Details

export default {

  //
  // State

  defaultState: {
    isFetching: false,
    isPopulated: false,
    error: null,
    pendingChanges: {},
    isSaving: false,
    saveError: null,
    item: {}
  },

  //
  // Action Handlers

  actionHandlers: {
    [FETCH_CAPTIONS_OPTIONS]: createFetchHandler(section, '/config/captions'),
    [SAVE_CAPTIONS_OPTIONS]: createSaveHandler(section, '/config/captions')
  },

  //
  // Reducers

  reducers: {
    [SET_CAPTIONS_OPTIONS_VALUE]: createSetSettingValueReducer(section)
  }

};
