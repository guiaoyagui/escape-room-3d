using System;
using System.Collections.Generic;
using UnityEngine;

namespace EscapeRoom
{
    /// <summary>Identificadores dos itens usados nos puzzles.</summary>
    public static class IdsItens
    {
        public const string Chave = "chave_armario";
        public const string Fusivel = "fusivel";
        public const string Cartao = "cartao_acesso";
    }

    /// <summary>Inventário simples: cada item existe no máximo uma vez.</summary>
    public class Inventario : MonoBehaviour
    {
        [Serializable]
        public class Item
        {
            public string id;
            public string nome;
        }

        [SerializeField] private List<Item> itens = new List<Item>();

        public event Action Mudou;

        public IReadOnlyList<Item> Itens => itens;

        public bool Possui(string id)
        {
            return itens.Exists(item => item.id == id);
        }

        /// <returns>false se o item já estava no inventário (evita duplicação).</returns>
        public bool Adicionar(string id, string nome)
        {
            if (string.IsNullOrEmpty(id) || Possui(id))
            {
                return false;
            }

            itens.Add(new Item { id = id, nome = nome });
            Mudou?.Invoke();
            return true;
        }

        public bool Remover(string id)
        {
            int removidos = itens.RemoveAll(item => item.id == id);
            if (removidos > 0)
            {
                Mudou?.Invoke();
            }

            return removidos > 0;
        }

        public string Descricao()
        {
            if (itens.Count == 0)
            {
                return "vazio";
            }

            return string.Join(", ", itens.ConvertAll(item => item.nome));
        }
    }
}
