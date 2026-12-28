function SendTextMessage(Handle: HWND; Msg: UINT; WParam: WPARAM; LParam: UnicodeString): LRESULT;
begin
  Result := SendMessage(Handle, Msg, WParam, NativeInt(PChar(LParam)));
end;

function SendStructMessage(Handle: HWND; Msg: UINT; WParam: WPARAM; const LParam): LRESULT;
begin
  Result := SendMessage(Handle, Msg, WParam, NativeInt(@LParam));
end;

function SendGetStructMessage(Handle: HWND; Msg: UINT; WParam: WPARAM; var LParam; Unused: Boolean): LRESULT;
begin
  Result := SendMessage(Handle, Msg, WParam, NativeInt(@LParam));
end;

function SendGetIntMessage(Handle: HWND; Msg: UINT; var WParam: Integer; var LParam: Integer): LRESULT;
begin
  Result := SendMessage(Handle, Msg, NativeUInt(@WParam), NativeInt(@LParam));
end;
