using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MinorShift.Emuera.GameData.Variable;

/// <summary>The MAP/XML/DT key sets of one save group (normal, global or static); they always travel together.</summary>
internal readonly struct EMDataKeySets
{
	public EMDataKeySets(HashSet<string> maps, HashSet<string> xmls, HashSet<string> dataTables)
	{
		Maps = maps;
		Xmls = xmls;
		DataTables = dataTables;
	}

	public HashSet<string> Maps { get; }
	public HashSet<string> Xmls { get; }
	public HashSet<string> DataTables { get; }

	/// <summary>The keys a normal save slot carries (RESETDATA and LOADDATA).</summary>
	public static EMDataKeySets Save()
	{
		return new EMDataKeySets(
			GlobalStatic.ConstantData.SaveMaps,
			GlobalStatic.ConstantData.SaveXmls,
			GlobalStatic.ConstantData.SaveDTs);
	}

	/// <summary>The keys global.sav carries (RESETGLOBAL and LOADGLOBAL).</summary>
	public static EMDataKeySets GlobalSave()
	{
		return new EMDataKeySets(
			GlobalStatic.ConstantData.GlobalSaveMaps,
			GlobalStatic.ConstantData.GlobalSaveXmls,
			GlobalStatic.ConstantData.GlobalSaveDTs);
	}

	/// <summary>The keys that belong to the game rather than to a slot; RESETGLOBAL clears them too.</summary>
	public static EMDataKeySets Static()
	{
		return new EMDataKeySets(
			GlobalStatic.ConstantData.StaticMaps,
			GlobalStatic.ConstantData.StaticXmls,
			GlobalStatic.ConstantData.StaticDTs);
	}
}

/// <summary>
/// Stages the MAP/XML/DT values for LOADDATA and LOADGLOBAL. The current data is visible to plugins
/// until commit. Clearing the old target tables can run plugin callbacks.
/// </summary>
internal sealed class EMDataLoadScope : IDisposable
{
	private readonly VariableData owner;
	private readonly EMDataKeySets keySets;
	private readonly EMDataState previous;
	private bool committed;
	private bool disposed;

	public EMDataState Staged { get; } = new();

	internal EMDataLoadScope(VariableData owner, EMDataKeySets keySets)
	{
		if (owner.IsLoadingEMData)
		{
			throw new InvalidOperationException("A saved game is already being loaded.");
		}

		this.owner = owner;
		this.keySets = keySets;
		previous = owner.EMData;
		owner.IsLoadingEMData = true;
	}

	/// <summary>
	/// Publishes the staged values and empties the old target maps and tables in place, including instances
	/// the file replaces. A constraint or a plugin callback can reject a table clear during commit.
	/// </summary>
	public void Commit()
	{
		ObjectDisposedException.ThrowIf(disposed, this);
		if (committed)
		{
			throw new InvalidOperationException("The saved game data has already been committed.");
		}

		EMDataState result = previous.Copy();
		result.RemoveXmls(keySets);
		result.MergeFrom(Staged);
		ClearPreviousTables();
		previous.ClearMaps(keySets);
		owner.EMData = result;
		committed = true;
	}

	private void ClearPreviousTables()
	{
		List<DataTable> targets = [];
		HashSet<DataTable> seen = new(ReferenceEqualityComparer.Instance);
		Dictionary<DataSet, bool> constraintStates = new(ReferenceEqualityComparer.Instance);
		// Clear omitted tables first, preserving the order within each group of keys.
		foreach (string key in keySets.DataTables.OrderBy(Staged.Tables.ContainsKey))
		{
			if (previous.Tables.TryGetValue(key, out DataTable? table) && seen.Add(table))
			{
				targets.Add(table);
				if (table.DataSet is DataSet set)
				{
					constraintStates.TryAdd(set, set.EnforceConstraints);
				}
			}
		}

		List<TableBackup> backups = new(targets.Count);
		foreach (DataTable table in targets)
		{
			backups.Add(new TableBackup(table));
		}
		foreach (DataSet set in constraintStates.Keys)
		{
			// Foreign keys and clear handlers can affect tables with no save key.
			foreach (DataTable table in set.Tables)
			{
				if (seen.Add(table))
				{
					backups.Add(new TableBackup(table));
				}
			}
		}

		try
		{
			foreach (DataTable table in targets)
			{
				table.Clear();
			}
			foreach (DataTable table in targets)
			{
				if (table.Rows.Count != 0)
				{
					throw new InvalidOperationException($"A clear callback left rows in saved table '{table.TableName}'.");
				}
			}
		}
		catch (Exception clearError)
		{
			RestorePreviousTables(backups, constraintStates, clearError);
			throw;
		}
	}

	private static void RestorePreviousTables(List<TableBackup> backups, Dictionary<DataSet, bool> constraintStates, Exception clearError)
	{
		List<Exception> errors = [clearError];
		try
		{
			foreach (DataSet set in constraintStates.Keys)
			{
				if (set.EnforceConstraints)
				{
					set.EnforceConstraints = false;
				}
			}
			for (int index = backups.Count - 1; index >= 0; index--)
			{
				try
				{
					backups[index].RestoreIfChanged();
				}
				catch (Exception restoreError)
				{
					errors.Add(restoreError);
				}
			}
		}
		finally
		{
			foreach ((DataSet set, bool enforce) in constraintStates)
			{
				try
				{
					if (set.EnforceConstraints != enforce)
					{
						set.EnforceConstraints = enforce;
					}
				}
				catch (Exception constraintError)
				{
					errors.Add(constraintError);
				}
			}
		}
		if (errors.Count > 1)
		{
			throw new AggregateException(errors);
		}
	}

	private sealed class TableBackup
	{
		public DataTable Table { get; }
		private readonly DataTable rows = new();
		private readonly Dictionary<int, object?[]> pendingEdits = [];

		public TableBackup(DataTable table)
		{
			Table = table;
			// Copy values without cloning expressions or constraints that depend on other tables in a plugin's DataSet.
			foreach (DataColumn column in table.Columns)
			{
				DataColumn copy = rows.Columns.Add(column.ColumnName, column.DataType);
				if (column.DataType == typeof(DateTime))
				{
					copy.DateTimeMode = column.DateTimeMode;
				}
			}
			foreach (DataRow row in table.Rows)
			{
				if (row.HasVersion(DataRowVersion.Proposed))
				{
					pendingEdits.Add(rows.Rows.Count, row.ItemArray);
				}
				rows.ImportRow(row);
			}
		}

		private bool MatchesBackup()
		{
			if (Table.Rows.Count != rows.Rows.Count)
			{
				return false;
			}
			for (int index = 0; index < rows.Rows.Count; index++)
			{
				DataRow live = Table.Rows[index];
				DataRow saved = rows.Rows[index];
				bool wasEditing = pendingEdits.TryGetValue(index, out object?[]? proposed);
				if (live.RowState != saved.RowState || live.RowError != saved.RowError || live.HasVersion(DataRowVersion.Proposed) != wasEditing)
				{
					return false;
				}
				foreach (DataColumn column in rows.Columns)
				{
					int i = column.Ordinal;
					if (live.GetColumnError(i) != saved.GetColumnError(i)
						|| (saved.HasVersion(DataRowVersion.Original) && !ValuesEqual(live[i, DataRowVersion.Original], saved[i, DataRowVersion.Original]))
						|| (saved.HasVersion(DataRowVersion.Current) && !ValuesEqual(live[i, DataRowVersion.Current], saved[i, DataRowVersion.Current]))
						|| (proposed != null && !ValuesEqual(live[i, DataRowVersion.Proposed], proposed[i])))
					{
						return false;
					}
				}
			}
			return true;
		}

		private static bool ValuesEqual(object? left, object? right)
		{
			return System.Collections.StructuralComparisons.StructuralEqualityComparer.Equals(left, right);
		}

		public void RestoreIfChanged()
		{
			if (MatchesBackup())
			{
				return;
			}
			if (Table is EMDataTable table)
			{
				table.RestoreRows(RestoreRows);
			}
			else
			{
				RestoreRows();
			}
		}

		private void RestoreRows()
		{
			DataSet? set = Table.DataSet;
			List<(ForeignKeyConstraint Key, Rule Delete, AcceptRejectRule Accept)> cascades = [];
			try
			{
				if (set != null && Table.Rows.Count > 0)
				{
					// Removing surviving parent rows during replay must not delete or accept changes in child tables.
					foreach (DataTable child in set.Tables)
					{
						foreach (Constraint constraint in child.Constraints)
						{
							if (constraint is ForeignKeyConstraint key && key.RelatedTable == Table)
							{
								cascades.Add((key, key.DeleteRule, key.AcceptRejectRule));
								key.DeleteRule = Rule.None;
								key.AcceptRejectRule = AcceptRejectRule.None;
							}
						}
					}
				}
				// Calling Clear again would re-enter the handler that rejected it.
				while (Table.Rows.Count > 0)
				{
					Table.Rows.RemoveAt(Table.Rows.Count - 1);
				}
				foreach (DataRow row in rows.Rows)
				{
					Table.ImportRow(row);
				}
			}
			finally
			{
				foreach ((ForeignKeyConstraint key, Rule delete, AcceptRejectRule accept) in cascades)
				{
					key.DeleteRule = delete;
					key.AcceptRejectRule = accept;
				}
			}
			foreach ((int index, object?[] values) in pendingEdits)
			{
				DataRow row = Table.Rows[index];
				row.BeginEdit();
				foreach (DataColumn column in Table.Columns)
				{
					object? value = values[column.Ordinal];
					bool readOnly = column.ReadOnly;
					if (readOnly && (column.Expression.Length != 0 || ValuesEqual(row[column], value)))
					{
						continue;
					}
					if (readOnly)
					{
						column.ReadOnly = false;
					}
					try
					{
						row[column] = value!;
					}
					finally
					{
						if (readOnly)
						{
							column.ReadOnly = true;
						}
					}
				}
			}
		}
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}

		disposed = true;
		owner.IsLoadingEMData = false;
	}
}
