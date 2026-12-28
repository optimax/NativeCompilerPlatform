program BooleanOfWiderOrdinals;
{ Boolean(X) of an integer of each size, a character and an enumeration wider than a byte (TO-DO-PAS "Native Pascal:
  Boolean(I) of a Wider Integer"): its low byte decides, as dcc64 37.0 casts it (Boolean($100) False, Boolean($101) True,
  Boolean($10000) False); ByteBool(X), WordBool(X) and LongBool(X) keep its low bits as they are, Ord giving them; the
  same at -O0 and -O2; dcc64's output. A Boolean cast of a value whose low byte is neither 0 nor 1 ($1FF, -1) is True in
  Native Pascal, Ord 1, where dcc64's keeps the byte, Ord 255 (the Language Reference's section 16, item 17), so its
  lines write Ord(X) <> 0 alone; a cast of another Boolean kind tests the whole value, as dcc64's does. }

{$APPTYPE CONSOLE}

type
  TWide = (w0, w1, w2, w256 = 256);

var
  S8: ShortInt;
  U8: Byte;
  S16: SmallInt;
  U16: Word;
  S32: Integer;
  U32: Cardinal;
  S64: Int64;
  U64: UInt64;
  NI: NativeInt;
  NU: NativeUInt;
  C: Char;
  E: TWide;
  WB: WordBool;
  B: Boolean;

procedure ShowB(const What: string; X: Boolean);
begin
  Write(What, ' ', Ord(X) <> 0, ' ', X, ' ');
  if X then Write('T') else Write('F');
  WriteLn;
end;

procedure ShowBB(const What: string; X: ByteBool);
begin
  Write(What, ' Ord ', Ord(X), ' ', X = True, ' ');
  if X then Write('T') else Write('F');
  WriteLn;
end;

procedure ShowWB(const What: string; X: WordBool);
begin
  Write(What, ' Ord ', Ord(X), ' ', X = True, ' ');
  if X then Write('T') else Write('F');
  WriteLn;
end;

procedure ShowLB(const What: string; X: LongBool);
begin
  Write(What, ' Ord ', Ord(X), ' ', X = True, ' ');
  if X then Write('T') else Write('F');
  WriteLn;
end;

procedure All(V: Int64);
begin
  WriteLn('--- ', V);
  S8 := ShortInt(V); U8 := Byte(V); S16 := SmallInt(V); U16 := Word(V); S32 := Integer(V); U32 := Cardinal(V); S64 := V;
  U64 := UInt64(V); NI := NativeInt(V); NU := NativeUInt(V);
  ShowB('B S8', Boolean(S8)); ShowB('B U8', Boolean(U8)); ShowB('B S16', Boolean(S16)); ShowB('B U16', Boolean(U16));
  ShowB('B S32', Boolean(S32)); ShowB('B U32', Boolean(U32)); ShowB('B S64', Boolean(S64)); ShowB('B U64', Boolean(U64));
  ShowB('B NI', Boolean(NI)); ShowB('B NU', Boolean(NU));
  ShowBB('BB S8', ByteBool(S8)); ShowBB('BB U8', ByteBool(U8)); ShowBB('BB S16', ByteBool(S16)); ShowBB('BB U16', ByteBool(U16));
  ShowBB('BB S32', ByteBool(S32)); ShowBB('BB U32', ByteBool(U32)); ShowBB('BB S64', ByteBool(S64)); ShowBB('BB U64', ByteBool(U64));
  ShowWB('WB S8', WordBool(S8)); ShowWB('WB U8', WordBool(U8)); ShowWB('WB S16', WordBool(S16)); ShowWB('WB U16', WordBool(U16));
  ShowWB('WB S32', WordBool(S32)); ShowWB('WB U32', WordBool(U32)); ShowWB('WB S64', WordBool(S64)); ShowWB('WB U64', WordBool(U64));
  ShowLB('LB S8', LongBool(S8)); ShowLB('LB U8', LongBool(U8)); ShowLB('LB S16', LongBool(S16)); ShowLB('LB U16', LongBool(U16));
  ShowLB('LB S32', LongBool(S32)); ShowLB('LB U32', LongBool(U32)); ShowLB('LB S64', LongBool(S64)); ShowLB('LB U64', LongBool(U64));
  if Boolean(S32) then WriteLn('if S32 yes') else WriteLn('if S32 no');
  if Boolean(S64) then WriteLn('if S64 yes') else WriteLn('if S64 no');
  if not Boolean(U16) then WriteLn('not U16 yes') else WriteLn('not U16 no');
  if Boolean(U32) and True then WriteLn('and U32 yes') else WriteLn('and U32 no');
end;

begin
  All($100);
  All($101);
  All($1FF);
  All($10000);
  All($10001);
  All($100000000);
  All($100000001);
  All(-1);
  All(-256);
  All(0);
  S32 := $300;
  B := Boolean(S32);
  WriteLn('assigned $300 ', Ord(B), ' ', B);
  S32 := $301;
  B := Boolean(S32);
  WriteLn('assigned $301 ', Ord(B), ' ', B, ' ', B = True);
  C := #$100;
  ShowB('B C $100', Boolean(C));
  C := #$101;
  ShowB('B C $101', Boolean(C));
  ShowBB('BB C $101', ByteBool(C));
  ShowWB('WB C $101', WordBool(C));
  E := w256;
  ShowB('B E 256', Boolean(E));
  E := w1;
  ShowB('B E 1', Boolean(E));
  U16 := $100;
  WB := WordBool(U16);
  ShowB('B WB $100', Boolean(WB));
  B := WB;
  WriteLn('B := WB $100 ', Ord(B), ' ', B);
end.

(* Output:
--- 256
B S8 FALSE FALSE F
B U8 FALSE FALSE F
B S16 FALSE FALSE F
B U16 FALSE FALSE F
B S32 FALSE FALSE F
B U32 FALSE FALSE F
B S64 FALSE FALSE F
B U64 FALSE FALSE F
B NI FALSE FALSE F
B NU FALSE FALSE F
BB S8 Ord 0 FALSE F
BB U8 Ord 0 FALSE F
BB S16 Ord 0 FALSE F
BB U16 Ord 0 FALSE F
BB S32 Ord 0 FALSE F
BB U32 Ord 0 FALSE F
BB S64 Ord 0 FALSE F
BB U64 Ord 0 FALSE F
WB S8 Ord 0 FALSE F
WB U8 Ord 0 FALSE F
WB S16 Ord 256 TRUE T
WB U16 Ord 256 TRUE T
WB S32 Ord 256 TRUE T
WB U32 Ord 256 TRUE T
WB S64 Ord 256 TRUE T
WB U64 Ord 256 TRUE T
LB S8 Ord 0 FALSE F
LB U8 Ord 0 FALSE F
LB S16 Ord 256 TRUE T
LB U16 Ord 256 TRUE T
LB S32 Ord 256 TRUE T
LB U32 Ord 256 TRUE T
LB S64 Ord 256 TRUE T
LB U64 Ord 256 TRUE T
if S32 no
if S64 no
not U16 yes
and U32 no
--- 257
B S8 TRUE TRUE T
B U8 TRUE TRUE T
B S16 TRUE TRUE T
B U16 TRUE TRUE T
B S32 TRUE TRUE T
B U32 TRUE TRUE T
B S64 TRUE TRUE T
B U64 TRUE TRUE T
B NI TRUE TRUE T
B NU TRUE TRUE T
BB S8 Ord 1 TRUE T
BB U8 Ord 1 TRUE T
BB S16 Ord 1 TRUE T
BB U16 Ord 1 TRUE T
BB S32 Ord 1 TRUE T
BB U32 Ord 1 TRUE T
BB S64 Ord 1 TRUE T
BB U64 Ord 1 TRUE T
WB S8 Ord 1 TRUE T
WB U8 Ord 1 TRUE T
WB S16 Ord 257 TRUE T
WB U16 Ord 257 TRUE T
WB S32 Ord 257 TRUE T
WB U32 Ord 257 TRUE T
WB S64 Ord 257 TRUE T
WB U64 Ord 257 TRUE T
LB S8 Ord 1 TRUE T
LB U8 Ord 1 TRUE T
LB S16 Ord 257 TRUE T
LB U16 Ord 257 TRUE T
LB S32 Ord 257 TRUE T
LB U32 Ord 257 TRUE T
LB S64 Ord 257 TRUE T
LB U64 Ord 257 TRUE T
if S32 yes
if S64 yes
not U16 no
and U32 yes
--- 511
B S8 TRUE TRUE T
B U8 TRUE TRUE T
B S16 TRUE TRUE T
B U16 TRUE TRUE T
B S32 TRUE TRUE T
B U32 TRUE TRUE T
B S64 TRUE TRUE T
B U64 TRUE TRUE T
B NI TRUE TRUE T
B NU TRUE TRUE T
BB S8 Ord -1 TRUE T
BB U8 Ord -1 TRUE T
BB S16 Ord -1 TRUE T
BB U16 Ord -1 TRUE T
BB S32 Ord -1 TRUE T
BB U32 Ord -1 TRUE T
BB S64 Ord -1 TRUE T
BB U64 Ord -1 TRUE T
WB S8 Ord -1 TRUE T
WB U8 Ord 255 TRUE T
WB S16 Ord 511 TRUE T
WB U16 Ord 511 TRUE T
WB S32 Ord 511 TRUE T
WB U32 Ord 511 TRUE T
WB S64 Ord 511 TRUE T
WB U64 Ord 511 TRUE T
LB S8 Ord -1 TRUE T
LB U8 Ord 255 TRUE T
LB S16 Ord 511 TRUE T
LB U16 Ord 511 TRUE T
LB S32 Ord 511 TRUE T
LB U32 Ord 511 TRUE T
LB S64 Ord 511 TRUE T
LB U64 Ord 511 TRUE T
if S32 yes
if S64 yes
not U16 no
and U32 yes
--- 65536
B S8 FALSE FALSE F
B U8 FALSE FALSE F
B S16 FALSE FALSE F
B U16 FALSE FALSE F
B S32 FALSE FALSE F
B U32 FALSE FALSE F
B S64 FALSE FALSE F
B U64 FALSE FALSE F
B NI FALSE FALSE F
B NU FALSE FALSE F
BB S8 Ord 0 FALSE F
BB U8 Ord 0 FALSE F
BB S16 Ord 0 FALSE F
BB U16 Ord 0 FALSE F
BB S32 Ord 0 FALSE F
BB U32 Ord 0 FALSE F
BB S64 Ord 0 FALSE F
BB U64 Ord 0 FALSE F
WB S8 Ord 0 FALSE F
WB U8 Ord 0 FALSE F
WB S16 Ord 0 FALSE F
WB U16 Ord 0 FALSE F
WB S32 Ord 0 FALSE F
WB U32 Ord 0 FALSE F
WB S64 Ord 0 FALSE F
WB U64 Ord 0 FALSE F
LB S8 Ord 0 FALSE F
LB U8 Ord 0 FALSE F
LB S16 Ord 0 FALSE F
LB U16 Ord 0 FALSE F
LB S32 Ord 65536 TRUE T
LB U32 Ord 65536 TRUE T
LB S64 Ord 65536 TRUE T
LB U64 Ord 65536 TRUE T
if S32 no
if S64 no
not U16 yes
and U32 no
--- 65537
B S8 TRUE TRUE T
B U8 TRUE TRUE T
B S16 TRUE TRUE T
B U16 TRUE TRUE T
B S32 TRUE TRUE T
B U32 TRUE TRUE T
B S64 TRUE TRUE T
B U64 TRUE TRUE T
B NI TRUE TRUE T
B NU TRUE TRUE T
BB S8 Ord 1 TRUE T
BB U8 Ord 1 TRUE T
BB S16 Ord 1 TRUE T
BB U16 Ord 1 TRUE T
BB S32 Ord 1 TRUE T
BB U32 Ord 1 TRUE T
BB S64 Ord 1 TRUE T
BB U64 Ord 1 TRUE T
WB S8 Ord 1 TRUE T
WB U8 Ord 1 TRUE T
WB S16 Ord 1 TRUE T
WB U16 Ord 1 TRUE T
WB S32 Ord 1 TRUE T
WB U32 Ord 1 TRUE T
WB S64 Ord 1 TRUE T
WB U64 Ord 1 TRUE T
LB S8 Ord 1 TRUE T
LB U8 Ord 1 TRUE T
LB S16 Ord 1 TRUE T
LB U16 Ord 1 TRUE T
LB S32 Ord 65537 TRUE T
LB U32 Ord 65537 TRUE T
LB S64 Ord 65537 TRUE T
LB U64 Ord 65537 TRUE T
if S32 yes
if S64 yes
not U16 no
and U32 yes
--- 4294967296
B S8 FALSE FALSE F
B U8 FALSE FALSE F
B S16 FALSE FALSE F
B U16 FALSE FALSE F
B S32 FALSE FALSE F
B U32 FALSE FALSE F
B S64 FALSE FALSE F
B U64 FALSE FALSE F
B NI FALSE FALSE F
B NU FALSE FALSE F
BB S8 Ord 0 FALSE F
BB U8 Ord 0 FALSE F
BB S16 Ord 0 FALSE F
BB U16 Ord 0 FALSE F
BB S32 Ord 0 FALSE F
BB U32 Ord 0 FALSE F
BB S64 Ord 0 FALSE F
BB U64 Ord 0 FALSE F
WB S8 Ord 0 FALSE F
WB U8 Ord 0 FALSE F
WB S16 Ord 0 FALSE F
WB U16 Ord 0 FALSE F
WB S32 Ord 0 FALSE F
WB U32 Ord 0 FALSE F
WB S64 Ord 0 FALSE F
WB U64 Ord 0 FALSE F
LB S8 Ord 0 FALSE F
LB U8 Ord 0 FALSE F
LB S16 Ord 0 FALSE F
LB U16 Ord 0 FALSE F
LB S32 Ord 0 FALSE F
LB U32 Ord 0 FALSE F
LB S64 Ord 0 FALSE F
LB U64 Ord 0 FALSE F
if S32 no
if S64 no
not U16 yes
and U32 no
--- 4294967297
B S8 TRUE TRUE T
B U8 TRUE TRUE T
B S16 TRUE TRUE T
B U16 TRUE TRUE T
B S32 TRUE TRUE T
B U32 TRUE TRUE T
B S64 TRUE TRUE T
B U64 TRUE TRUE T
B NI TRUE TRUE T
B NU TRUE TRUE T
BB S8 Ord 1 TRUE T
BB U8 Ord 1 TRUE T
BB S16 Ord 1 TRUE T
BB U16 Ord 1 TRUE T
BB S32 Ord 1 TRUE T
BB U32 Ord 1 TRUE T
BB S64 Ord 1 TRUE T
BB U64 Ord 1 TRUE T
WB S8 Ord 1 TRUE T
WB U8 Ord 1 TRUE T
WB S16 Ord 1 TRUE T
WB U16 Ord 1 TRUE T
WB S32 Ord 1 TRUE T
WB U32 Ord 1 TRUE T
WB S64 Ord 1 TRUE T
WB U64 Ord 1 TRUE T
LB S8 Ord 1 TRUE T
LB U8 Ord 1 TRUE T
LB S16 Ord 1 TRUE T
LB U16 Ord 1 TRUE T
LB S32 Ord 1 TRUE T
LB U32 Ord 1 TRUE T
LB S64 Ord 1 TRUE T
LB U64 Ord 1 TRUE T
if S32 yes
if S64 yes
not U16 no
and U32 yes
--- -1
B S8 TRUE TRUE T
B U8 TRUE TRUE T
B S16 TRUE TRUE T
B U16 TRUE TRUE T
B S32 TRUE TRUE T
B U32 TRUE TRUE T
B S64 TRUE TRUE T
B U64 TRUE TRUE T
B NI TRUE TRUE T
B NU TRUE TRUE T
BB S8 Ord -1 TRUE T
BB U8 Ord -1 TRUE T
BB S16 Ord -1 TRUE T
BB U16 Ord -1 TRUE T
BB S32 Ord -1 TRUE T
BB U32 Ord -1 TRUE T
BB S64 Ord -1 TRUE T
BB U64 Ord -1 TRUE T
WB S8 Ord -1 TRUE T
WB U8 Ord 255 TRUE T
WB S16 Ord -1 TRUE T
WB U16 Ord -1 TRUE T
WB S32 Ord -1 TRUE T
WB U32 Ord -1 TRUE T
WB S64 Ord -1 TRUE T
WB U64 Ord -1 TRUE T
LB S8 Ord -1 TRUE T
LB U8 Ord 255 TRUE T
LB S16 Ord -1 TRUE T
LB U16 Ord 65535 TRUE T
LB S32 Ord -1 TRUE T
LB U32 Ord -1 TRUE T
LB S64 Ord -1 TRUE T
LB U64 Ord -1 TRUE T
if S32 yes
if S64 yes
not U16 no
and U32 yes
--- -256
B S8 FALSE FALSE F
B U8 FALSE FALSE F
B S16 FALSE FALSE F
B U16 FALSE FALSE F
B S32 FALSE FALSE F
B U32 FALSE FALSE F
B S64 FALSE FALSE F
B U64 FALSE FALSE F
B NI FALSE FALSE F
B NU FALSE FALSE F
BB S8 Ord 0 FALSE F
BB U8 Ord 0 FALSE F
BB S16 Ord 0 FALSE F
BB U16 Ord 0 FALSE F
BB S32 Ord 0 FALSE F
BB U32 Ord 0 FALSE F
BB S64 Ord 0 FALSE F
BB U64 Ord 0 FALSE F
WB S8 Ord 0 FALSE F
WB U8 Ord 0 FALSE F
WB S16 Ord -256 TRUE T
WB U16 Ord -256 TRUE T
WB S32 Ord -256 TRUE T
WB U32 Ord -256 TRUE T
WB S64 Ord -256 TRUE T
WB U64 Ord -256 TRUE T
LB S8 Ord 0 FALSE F
LB U8 Ord 0 FALSE F
LB S16 Ord -256 TRUE T
LB U16 Ord 65280 TRUE T
LB S32 Ord -256 TRUE T
LB U32 Ord -256 TRUE T
LB S64 Ord -256 TRUE T
LB U64 Ord -256 TRUE T
if S32 no
if S64 no
not U16 yes
and U32 no
--- 0
B S8 FALSE FALSE F
B U8 FALSE FALSE F
B S16 FALSE FALSE F
B U16 FALSE FALSE F
B S32 FALSE FALSE F
B U32 FALSE FALSE F
B S64 FALSE FALSE F
B U64 FALSE FALSE F
B NI FALSE FALSE F
B NU FALSE FALSE F
BB S8 Ord 0 FALSE F
BB U8 Ord 0 FALSE F
BB S16 Ord 0 FALSE F
BB U16 Ord 0 FALSE F
BB S32 Ord 0 FALSE F
BB U32 Ord 0 FALSE F
BB S64 Ord 0 FALSE F
BB U64 Ord 0 FALSE F
WB S8 Ord 0 FALSE F
WB U8 Ord 0 FALSE F
WB S16 Ord 0 FALSE F
WB U16 Ord 0 FALSE F
WB S32 Ord 0 FALSE F
WB U32 Ord 0 FALSE F
WB S64 Ord 0 FALSE F
WB U64 Ord 0 FALSE F
LB S8 Ord 0 FALSE F
LB U8 Ord 0 FALSE F
LB S16 Ord 0 FALSE F
LB U16 Ord 0 FALSE F
LB S32 Ord 0 FALSE F
LB U32 Ord 0 FALSE F
LB S64 Ord 0 FALSE F
LB U64 Ord 0 FALSE F
if S32 no
if S64 no
not U16 yes
and U32 no
assigned $300 0 FALSE
assigned $301 1 TRUE TRUE
B C $100 FALSE FALSE F
B C $101 TRUE TRUE T
BB C $101 Ord 1 TRUE T
WB C $101 Ord 257 TRUE T
B E 256 FALSE FALSE F
B E 1 TRUE TRUE T
B WB $100 TRUE TRUE T
B := WB $100 1 TRUE
*)
