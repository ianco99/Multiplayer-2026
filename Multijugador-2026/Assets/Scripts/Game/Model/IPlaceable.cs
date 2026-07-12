namespace Game.Model
{
	public interface IPlaceable
	{
		public int GetX();
		public int GetY();
		
		public void SetX(int x);
		public void SetY(int y);
	}
}