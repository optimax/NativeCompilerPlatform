function SendEMGetTextExMessage(Wnd: HWND; Msg: UINT; const GetTextEx: TGetTextEx; var Text: string): LRESULT;
begin
  SetLength(Text, GetTextEx.cb div SizeOf(Char));
  Result := SendMessage(Wnd, Msg, WPARAM(@GetTextEx), LPARAM(PChar(Text)));
  if (Result >= 0) and (Result < Length(Text)) then SetLength(Text, Result);
end;
