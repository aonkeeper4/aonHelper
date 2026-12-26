using System.Globalization;

namespace Celeste.Mod.aonHelper.Helpers;

public static class Extensions
{
    extension(Rectangle rect)
    {
        public Vector2 TopLeft() => new(rect.Left, rect.Top);
        public Vector2 TopRight() => new(rect.Right, rect.Top);
        public Vector2 BottomLeft() => new(rect.Left, rect.Bottom);
        public Vector2 BottomRight() => new(rect.Right, rect.Bottom);

        public Rectangle Pad(int x, int y) => new(rect.X - x, rect.Y - y, rect.Width + x * 2, rect.Height + y * 2);
    }

    extension<TSource>(IEnumerable<TSource> source)
    {
        public int LastIndexWhere(Func<TSource, bool> predicate)
        {
            int index = 0;
            int resultIndex = -1;
            foreach (TSource item in source)
            {
                if (predicate.Invoke(item)) resultIndex = index;
                index++;
            }
            return resultIndex;
        }
    }

    extension(EntityData data)
    {
        public T? Nullable<T>(string key) where T : struct, IParsable<T>
        {
            string value = data.Attr(key);
            return string.IsNullOrEmpty(value) ? null : T.Parse(value, CultureInfo.InvariantCulture);
        }

        public Color? HexColorNullable(string key)
        {
            string value = data.Attr(key);
            return string.IsNullOrEmpty(value) ? null : Calc.HexToColor(value);
        }
        
        public Color[] HexColorArray(string key, Color[] defaultValue = null)
        {
            string value = data.Attr(key);
            if (string.IsNullOrEmpty(value))
                return defaultValue ?? [];

            return value.Split(",", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Select(Calc.HexToColor)
                        .ToArray();
        }

        public ConditionHelper.Condition Condition(string key, bool defaultValueIfEmpty = true)
            => ConditionHelper.Create(data.Attr(key), defaultValueIfEmpty);
    }

    extension(Calc)
    {
        // `%`, but it behaves nicely with negative numbers (why does only python do this correctly?)
        public static float Mod(float x, float m)
            => (x % m + m) % m;

        public static int Mod(int x, int m)
            => (x % m + m) % m;
    }

    extension(Camera camera)
    {
        public Rectangle GetBounds()
        {
            int top = (int) camera.Top, bottom = (int) camera.Bottom, left = (int) camera.Left, right = (int) camera.Right;
            return new Rectangle(left, top, right - left, bottom - top);
        }
    }

    extension(MapData mapData)
    {
        public bool ContainsMatchingSID(string sid)
            => mapData.Levels.SelectMany(levelData => levelData.Entities).Any(entityData => entityData.Name == sid)
               || mapData.Levels.SelectMany(levelData => levelData.Triggers).Any(entityData => entityData.Name == sid);

        public bool ContainsMatchingSID(Func<string, bool> predicate)
            => mapData.Levels.SelectMany(levelData => levelData.Entities).Any(entityData => predicate(entityData.Name))
               || mapData.Levels.SelectMany(levelData => levelData.Triggers).Any(entityData => predicate(entityData.Name));
    }

    extension(Type type)
    {
        public bool IsOrIsSubclassOf(Type potentialBase)
            => type == potentialBase || type.IsSubclassOf(potentialBase);
    }

    extension(Tracker tracker)
    {
        public Entity GetEntityExact<T>() where T : Entity
            => tracker.GetEntity<T>() is { } entity && entity.GetType() == typeof(T) ? entity : null;
        public IEnumerable<Entity> GetEntitiesExact<T>() where T : Entity
            => tracker.GetEntities<T>().Where(e => e.GetType() == typeof(T));

        public Component GetComponentExact<T>() where T : Component
            => tracker.GetComponent<T>() is { } component && component.GetType() == typeof(T) ? component : null;
        public IEnumerable<Component> GetComponentsExact<T>() where T : Component
            => tracker.GetComponents<T>().Where(c => c.GetType() == typeof(T));
    }

    extension(Entity entity)
    {
        public void AddAt(Component component, int index)
        {
            entity.Components.components.Insert(index, component);
            component.Added(entity);
        }

        public bool CollideCheckExact<T>() where T : Entity
            => Collide.Check(entity, entity.Scene.Tracker.GetEntitiesExact<T>());
        public bool CollideCheckExact<T>(Vector2 at) where T : Entity
            => Collide.Check(entity, entity.Scene.Tracker.GetEntitiesExact<T>(), at);
        
        public bool CollideCheckByComponentExact<T>() where T : Component
            => entity.Scene.Tracker.GetComponentsExact<T>().Any(c => Collide.Check(entity, c.Entity));
        public bool CollideCheckByComponentExact<T>(Vector2 at) where T : Component
            => entity.Scene.Tracker.GetComponentsExact<T>().Any(c => Collide.Check(entity, c.Entity, at));
    }

    extension(ILCursor cursor)
    {
        public VariableDefinition AddVariable(Type type)
        {
            VariableDefinition variableDefinition = new(cursor.Context.Import(type));
            cursor.Body.Variables.Add(variableDefinition);
            return variableDefinition;
        }

        public VariableDefinition AddVariable<T>()
            => cursor.AddVariable(typeof(T));

        /// <summary>
        /// Go to the next match of a given IL sequence, allowing up to <paramref name="maxInstructionSpread"/> instructions of tolerance if the instructions are not sequential (i.e. if something else hooks the same sequence).
        /// </summary>
        /// <param name="cursor">The IL cursor to look for a match in.</param>
        /// <param name="moveType">The move type to use.</param>
        /// <param name="maxInstructionSpread">The amount of instructions between predicate matches to still consider as a successful match.</param>
        /// <param name="predicates">The IL instructions to match against.</param>
        /// <remarks>
        /// This function picks the first match, which might not have the least possible instruction spread.<br/>
        /// For that, see <see cref="ILCursorExtensions.TryGotoNextBestFit(ILCursor,MoveType,int,Func&lt;Instruction,bool&gt;[])"/>.
        /// </remarks>
        /// <returns>Whether a match has been found, and the cursor has been moved.</returns>
        public bool TryGotoNextFirstFit(MoveType moveType, int maxInstructionSpread, params Func<Instruction, bool>[] predicates)
        {
            if (predicates.Length == 0)
                throw new ArgumentException("No predicates given.");

            if (predicates.Length == 1)
                return cursor.TryGotoNext(moveType, predicates[0]);

            int matchFrom = -1, matchTo = -1;
            while (cursor.TryGotoNext(MoveType.Before, predicates[0]))
            {
                matchFrom = cursor.Index++;
                bool flag = true;
                for (int i = 1; i < predicates.Length; i++)
                {
                    Func<Instruction, bool> func = predicates[i];
                    int index = cursor.Index;
                    if (!cursor.TryGotoNext(MoveType.After, func))
                    {
                        flag = false;
                        break;
                    }

                    int instructionSpread = cursor.Index - index;
                    if (instructionSpread > maxInstructionSpread)
                    {
                        flag = false;
                        break;
                    }
                }

                if (flag)
                {
                    matchTo = cursor.Index;
                    break;
                }

                cursor.Index = matchFrom + 1;
            }

            if (matchFrom == -1 || matchTo == -1)
                return false;

            cursor.Index = moveType != MoveType.After ? matchFrom : matchTo;
            if (moveType == MoveType.AfterLabel)
                cursor.MoveAfterLabels();

            return true;
        }

        /// <summary>
        /// Go to the previous match of a given IL sequence, allowing up to <paramref name="maxInstructionSpread"/> instructions of tolerance if the instructions are not sequential (i.e. if something else hooks the same sequence).
        /// </summary>
        /// <param name="cursor">The IL cursor to look for a match in.</param>
        /// <param name="moveType">The move type to use.</param>
        /// <param name="maxInstructionSpread">The amount of instructions between predicate matches to still consider as a successful match.</param>
        /// <param name="predicates">The IL instructions to match against.</param>
        /// <remarks>
        /// This function picks the first match, which might not have the least possible instruction spread.<br/>
        /// For that, see <see cref="ILCursorExtensions.TryGotoPrevBestFit(ILCursor,MoveType,int,Func&lt;Instruction,bool&gt;[])"/>.
        /// </remarks>
        /// <returns>Whether a match has been found, and the cursor has been moved.</returns>
        public bool TryGotoPrevFirstFit(MoveType moveType, int maxInstructionSpread, params Func<Instruction, bool>[] predicates)
        {
            if (predicates.Length == 0)
                throw new ArgumentException("No predicates given.");

            if (predicates.Length == 1)
                return cursor.TryGotoPrev(moveType, predicates[0]);

            int matchFrom = -1, matchTo = -1;
            while (cursor.TryGotoPrev(MoveType.Before, predicates[0]))
            {
                matchFrom = cursor.Index++;
                bool flag = true;
                for (int i = 1; i < predicates.Length; i++)
                {
                    Func<Instruction, bool> func = predicates[i];
                    int index = cursor.Index;
                    if (!cursor.TryGotoNext(MoveType.After, func))
                    {
                        flag = false;
                        break;
                    }

                    int instructionSpread = cursor.Index - index;
                    if (instructionSpread > maxInstructionSpread)
                    {
                        flag = false;
                        break;
                    }
                }

                if (flag)
                {
                    matchTo = cursor.Index;
                    break;
                }

                cursor.Index = matchFrom;
            }

            if (matchFrom == -1 || matchTo == -1)
                return false;

            cursor.Index = moveType != MoveType.After ? matchFrom : matchTo;
            if (moveType == MoveType.AfterLabel)
                cursor.MoveAfterLabels();

            return true;
        }

        /// <summary>
        /// Go to the next match of a given IL sequence, allowing up to <paramref name="maxInstructionSpread"/> instructions of tolerance if the instructions are not sequential (i.e. if something else hooks the same sequence), checking the match in reverse order.
        /// </summary>
        /// <param name="cursor">The IL cursor to look for a match in.</param>
        /// <param name="moveType">The move type to use.</param>
        /// <param name="maxInstructionSpread">The amount of instructions between predicate matches to still consider as a successful match.</param>
        /// <param name="predicates">The IL instructions to match against.</param>
        /// <remarks>
        /// This function picks the first match, which might not have the least possible instruction spread.<br/>
        /// For that, see <see cref="ILCursorExtensions.TryGotoNextBestFit(ILCursor,MoveType,int,Func&lt;Instruction,bool&gt;[])"/>.<br/>
        /// This function also checks its match predicates in reverse order, starting from the last.<br/>
        /// If you do not want this behavior, see <see cref="TryGotoNextFirstFit"/>.
        /// </remarks>
        /// <returns>Whether a match has been found, and the cursor has been moved.</returns>
        public bool TryGotoNextFirstFitReversed(MoveType moveType, int maxInstructionSpread, params Func<Instruction, bool>[] predicates)
        {
            if (predicates.Length == 0)
                throw new ArgumentException("No predicates given.");

            if (predicates.Length == 1)
                return cursor.TryGotoNext(moveType, predicates[0]);

            int matchFrom = -1, matchTo = -1;
            while (cursor.TryGotoNext(MoveType.Before, predicates[^1]))
            {
                matchTo = cursor.Index + 1;
                bool flag = true;
                for (int i = predicates.Length - 2; i >= 0; i--)
                {
                    Func<Instruction, bool> func = predicates[i];
                    int index = cursor.Index;
                    if (!cursor.TryGotoPrev(MoveType.Before, func))
                    {
                        flag = false;
                        break;
                    }

                    int instructionSpread = index - cursor.Index;
                    if (instructionSpread > maxInstructionSpread)
                    {
                        flag = false;
                        break;
                    }
                }

                if (flag)
                {
                    matchFrom = cursor.Index;
                    break;
                }

                cursor.Index = matchTo + 1;
            }

            if (matchFrom == -1 || matchTo == -1)
                return false;

            cursor.Index = moveType != MoveType.After ? matchFrom : matchTo;
            if (moveType == MoveType.AfterLabel)
                cursor.MoveAfterLabels();

            return true;
        }

        /// <summary>
        /// Go to the previous match of a given IL sequence, allowing up to <paramref name="maxInstructionSpread"/> instructions of tolerance if the instructions are not sequential (i.e. if something else hooks the same sequence), checking the match in reverse order.
        /// </summary>
        /// <param name="cursor">The IL cursor to look for a match in.</param>
        /// <param name="moveType">The move type to use.</param>
        /// <param name="maxInstructionSpread">The amount of instructions between predicate matches to still consider as a successful match.</param>
        /// <param name="predicates">The IL instructions to match against.</param>
        /// <remarks>
        /// This function picks the first match, which might not have the least possible instruction spread.<br/>
        /// For that, see <see cref="ILCursorExtensions.TryGotoPrevBestFit(ILCursor,MoveType,int,Func&lt;Instruction,bool&gt;[])"/>.<br/>
        /// This function also checks its match predicates in reverse order, starting from the last.<br/>
        /// If you do not want this behavior, see <see cref="TryGotoNextFirstFit"/>.
        /// </remarks>
        /// <returns>Whether a match has been found, and the cursor has been moved.</returns>
        public bool TryGotoPrevFirstFitReversed(MoveType moveType, int maxInstructionSpread, params Func<Instruction, bool>[] predicates)
        {
            if (predicates.Length == 0)
                throw new ArgumentException("No predicates given.");

            if (predicates.Length == 1)
                return cursor.TryGotoPrev(moveType, predicates[0]);

            int matchFrom = -1, matchTo = -1;
            while (cursor.TryGotoPrev(MoveType.Before, predicates[^1]))
            {
                matchTo = cursor.Index + 1;
                bool flag = true;
                for (int i = predicates.Length - 2; i >= 0; i--)
                {
                    Func<Instruction, bool> func = predicates[i];
                    int index = cursor.Index;
                    if (!cursor.TryGotoPrev(MoveType.Before, func))
                    {
                        flag = false;
                        break;
                    }

                    int instructionSpread = index - cursor.Index;
                    if (instructionSpread > maxInstructionSpread)
                    {
                        flag = false;
                        break;
                    }
                }

                if (flag)
                {
                    matchFrom = cursor.Index;
                    break;
                }

                cursor.Index = matchFrom;
            }

            if (matchFrom == -1 || matchTo == -1)
                return false;

            cursor.Index = moveType != MoveType.After ? matchFrom : matchTo;
            if (moveType == MoveType.AfterLabel)
                cursor.MoveAfterLabels();

            return true;
        }
    }
}
