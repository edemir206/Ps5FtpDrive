// Protection.cs - pastas do PS5 que podem inutilizar o console.
//
// Com o "modo protegido" ligado (padrao), essas pastas nao aparecem na unidade
// e nao podem ser montadas diretamente. O bloqueio e de interface (filtros do
// rclone + validacao): serve para evitar acidente, nao como barreira de seguranca.

using System;
using System.Collections.Generic;

namespace Ps5FtpDrive
{
    internal static class Protection
    {
        /// <summary>Nomes (na raiz do console) que escondemos/bloqueamos.</summary>
        public static readonly string[] Names =
        {
            "system",
            "system_data",
            "system_ex",
            "system_tmp",
            "preinst",
            "preinst2",
            "update",
            "app_tmp",
            "app_temp0",
            "app_temp1",
            "mnt",
            "devlog",
            "devbin",
            "original_system_data",
            "original_user",
            "dev",
            "host",
            "host0",
            "hostapp"
        };

        /// <summary>Prefixo com curinga para os app_temp* futuros.</summary>
        private const string TempPrefix = "app_temp";

        /// <summary>
        /// Verifica se o caminho (sem barra inicial) cai dentro de uma pasta
        /// protegida. Devolve o nome protegido que casou.
        /// </summary>
        public static bool IsProtected(string path, out string matched)
        {
            matched = null;
            if (string.IsNullOrEmpty(path)) return false;

            string p = path.Trim('/').ToLowerInvariant();
            if (p.Length == 0) return false;

            int slash = p.IndexOf('/');
            string first = slash < 0 ? p : p.Substring(0, slash);

            foreach (string name in Names)
            {
                if (first == name)
                {
                    matched = name;
                    return true;
                }
            }

            if (first.StartsWith(TempPrefix, StringComparison.Ordinal))
            {
                matched = first;
                return true;
            }

            return false;
        }

        /// <summary>Uma entrada de diretorio (na raiz) deve ser escondida?</summary>
        public static bool IsHiddenName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;

            string n = name.Trim('/').ToLowerInvariant();
            int slash = n.IndexOf('/');
            if (slash >= 0) n = n.Substring(0, slash);

            foreach (string p in Names)
            {
                if (n == p) return true;
            }
            return n.StartsWith(TempPrefix, StringComparison.Ordinal);
        }

        /// <summary>
        /// Argumentos --exclude do rclone. Aplicados apenas quando montamos a raiz;
        /// os padroes sao relativos a raiz do remote.
        /// </summary>
        public static void AddExcludeArgs(List<string> args)
        {
            foreach (string name in Names)
            {
                args.Add("--exclude");
                args.Add("/" + name);
                args.Add("--exclude");
                args.Add("/" + name + "/**");
            }

            args.Add("--exclude");
            args.Add("/" + TempPrefix + "*");
            args.Add("--exclude");
            args.Add("/" + TempPrefix + "*/**");
        }
    }
}
