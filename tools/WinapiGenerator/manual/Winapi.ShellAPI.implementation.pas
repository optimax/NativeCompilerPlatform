{ The helper's routine, written for Native Pascal (TO-DO-PAS "Compile VCL: The Windows Units of the Common Controls and
  the Shell"). }

function NotifyIconDataSize: Integer;
begin
  Result := SizeOf(TNotifyIconDataW);
end;

class function TNotifyIconDataWHelper.SizeOf: Integer;
begin
  Result := NotifyIconDataSize;
end;
