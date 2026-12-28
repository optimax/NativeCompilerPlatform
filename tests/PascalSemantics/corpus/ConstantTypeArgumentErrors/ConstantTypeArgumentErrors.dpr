program ConstantTypeArgumentErrors;
{ Integer constants and nil that give a generic routine's type parameter different types, as dcc64 37.0 reports them
  (TO-DO-PAS "Native Pascal: A Type Parameter Inferred From an Integer Constant or nil"): constants of different ranges
  (0..127 and 0..32767, 0..127 and a Byte, a ShortInt and 0..127, 0..32767 and an Int64), nil beside a constant, given
  to the type parameter itself, E2532 at the call. Two constants of one range, and nil twice, are one type. }

{$APPTYPE CONSOLE}

type
  TUtil = class
    class procedure Two<T>(X, Y: T);
    class procedure Three<T>(const X, Y, Z: T);
  end;

class procedure TUtil.Two<T>(X, Y: T);
begin
end;

class procedure TUtil.Three<T>(const X, Y, Z: T);
begin
end;

begin
  TUtil.Two(5, 300);
  TUtil.Two(5, 200);
  TUtil.Two(-1, 5);
  TUtil.Two(300, 5000000000);
  TUtil.Two(nil, 5);
  TUtil.Two(5, nil);
  TUtil.Three(5, 6, 300);
  TUtil.Three(1, 2, -3);
  TUtil.Two(5, 6);
  TUtil.Two(nil, nil);
  TUtil.Three(1000, 2000, 3000);
end.
