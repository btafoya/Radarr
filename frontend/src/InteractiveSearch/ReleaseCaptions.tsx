import React from 'react';
import Label from 'Components/Label';
import Tooltip from 'Components/Tooltip/Tooltip';
import { kinds, tooltipPositions } from 'Helpers/Props';
import { ReleaseCaptions as ReleaseCaptionsModel } from 'typings/Release';
import translate from 'Utilities/String/translate';

const matchLabels = {
  exact: () => translate('CaptionMatchExact'),
  close: () => translate('CaptionMatchClose'),
  group: () => translate('CaptionMatchGroup'),
};

interface ReleaseCaptionsProps {
  captions?: ReleaseCaptionsModel;
}

function ReleaseCaptions({ captions }: ReleaseCaptionsProps) {
  if (!captions) {
    return null;
  }

  const { match, subtitle, hearingImpaired, downloadCount, available } =
    captions;

  if (match === 'none') {
    return available ? (
      <Label
        kind={kinds.DEFAULT}
        outline={true}
        title={translate('CaptionsNoMatchTooltip', { count: available })}
      >
        {translate('CaptionsAvailableCount', { count: available })}
      </Label>
    ) : (
      <Label
        kind={kinds.DANGER}
        outline={true}
        title={translate('CaptionsNoneTooltip')}
      >
        {translate('CaptionsNone')}
      </Label>
    );
  }

  return (
    <Tooltip
      anchor={
        <span>
          <Label
            kind={match === 'group' ? kinds.WARNING : kinds.SUCCESS}
            outline={match !== 'exact'}
          >
            {matchLabels[match]()}
          </Label>

          {hearingImpaired ? <Label kind={kinds.INFO}>SDH</Label> : null}
        </span>
      }
      tooltip={
        <div>
          <div>{subtitle}</div>
          <div>
            {translate('CaptionsDownloadCount', { count: downloadCount })}
          </div>
        </div>
      }
      position={tooltipPositions.LEFT}
    />
  );
}

export default ReleaseCaptions;
