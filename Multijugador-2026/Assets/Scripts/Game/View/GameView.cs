using System.Collections.Generic;
using Game.Model;
using Game.Net;
using UnityEngine;

namespace Game.View
{
    public sealed class GameView : MonoBehaviour
    {
        [SerializeField] private MatchDirector matchDirector;
        [SerializeField] private UnitView unitPrefab;
        [SerializeField] private CastleView castlePrefab;
        [SerializeField] private Material faction0Material;
        [SerializeField] private Material faction1Material;

        private readonly Dictionary<int, UnitView> unitViews = new Dictionary<int, UnitView>();
        private readonly Dictionary<int, CastleView> castleViews = new Dictionary<int, CastleView>();

        public Material GetFactionMaterial(int factionId)
        {
            return factionId == 0 ? faction0Material : faction1Material;
        }

        public static Vector3 GridToWorld(int x, int y)
        {
            return new Vector3(x, 0f, y);
        }

        private void Update()
        {
            GameModel model = matchDirector.Model;

            if (model == null)
                return;

            ReconcileCastles(model);
            ReconcileUnits(model);
        }

        private void ReconcileCastles(GameModel model)
        {
            for (int i = 0; i < model.castles.Length; i++)
            {
                CastleModel castle = model.castles[i];

                if (!castleViews.TryGetValue(i, out CastleView view))
                {
                    view = Instantiate(castlePrefab, GridToWorld(castle.x, castle.y), Quaternion.identity);
                    view.Bind(i, this);
                    castleViews[i] = view;
                }

                view.Refresh(castle);
            }
        }

        private void ReconcileUnits(GameModel model)
        {
            for (int i = 0; i < model.units.Length; i++)
            {
                UnitModel unit = model.units[i];
                bool hasView = unitViews.TryGetValue(i, out UnitView view);

                if (!unit.IsAlive)
                {
                    if (hasView)
                    {
                        Destroy(view.gameObject);
                        unitViews.Remove(i);
                    }

                    continue;
                }

                if (!hasView)
                {
                    view = Instantiate(unitPrefab, GridToWorld(unit.x, unit.y), Quaternion.identity);
                    view.Bind(i, unit.factionId, this);
                    unitViews[i] = view;
                }

                view.Refresh(unit);
            }
        }
    }
}
